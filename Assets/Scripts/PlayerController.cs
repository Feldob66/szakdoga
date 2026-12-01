using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// One golf ball: aiming with the mouse, trajectory preview, shooting, bouncing and turn handling.
/// </summary>
public class PlayerController : MonoBehaviour
{
    public const int MAX_SHOTS = 13;
    public static readonly Color PLAYER_1_COLOR = new Color(1f, 0.647f, 0f, 1f); // #FFA500
    public static readonly Color PLAYER_2_COLOR = Color.green;

    private const float SHOT_POWER = 3.6f;
    private const float MIN_BOUNCE_SPEED = 0.5f;
    private const float TRAJECTORY_TIME_STEP = 0.1f;
    private const float MIN_PULL_DISTANCE = 0.5f;
    private const float WALL_BOUNCE_MULTIPLIER = 1.4f;

    [Header("Trajectory Settings")]
    [SerializeField] private float maxPullDistance = 3f;

    [Header("Prediction Visuals")]
    [SerializeField] private int dotCount = 20;
    [SerializeField] private GameObject trajectoryPointPrefab;
    [SerializeField] private LineRenderer powerLineRenderer;
    [SerializeField] private LineRenderer lineRenderer;

    [Header("Movement Settings")]
    [SerializeField] private float stopVelocity = 0.02f;

    public bool HasCompletedHole = false;
    public int currentHole;
    public static int firstKickCount = 0;
    public static bool hasFirstKickRepositioned = false;
    public float speedMultiplier = 1f;
    public int playerIndex;
    public bool isMyTurn;
    public int shotCount;

    public Rigidbody Rb { get { return rb; } }
    public int ShotCount { get { return shotCount; } }

    private IBounceStrategy bounceStrategy;
    private Rigidbody rb;
    private MeshRenderer meshRenderer;
    private SphereCollider sphereCollider;
    private Camera playerCamera;
    private MenuController menuController;
    private ScoreHandler scoreHandler;
    private AudioSource pop;
    private Transform respawnPoint;
    private Vector3 originalStartPosition;

    private bool isIdle = true;
    private bool isAiming;
    private readonly List<GameObject> trajectoryPoints = new List<GameObject>();
    private List<Vector3> lastCalculatedTrajectory;
    private Vector3 currentPullPoint;
    private Vector3 lastValidPosition;

    private Color PlayerColor { get { return playerIndex == 0 ? PLAYER_1_COLOR : PLAYER_2_COLOR; } }

    /// <summary>
    /// Caches the renderer and collider and gives the ball its own material copy.
    /// </summary>
    private void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        sphereCollider = GetComponent<SphereCollider>();
        meshRenderer.material = new Material(meshRenderer.sharedMaterial);
    }

    /// <summary>
    /// Looks up scene references, colours the ball and builds the trajectory dots.
    /// </summary>
    private void Start()
    {
        pop = GetComponent<AudioSource>();
        rb = GetComponent<Rigidbody>();
        Mesh ballMesh = GetComponent<MeshFilter>().mesh;
        bounceStrategy = new DefaultBounceStrategy();

        sphereCollider.center = ballMesh.bounds.center;
        rb.centerOfMass = ballMesh.bounds.center;

        respawnPoint = GameObject.Find("RespawnPoint").transform;
        menuController = GameObject.Find("Canvas").GetComponent<MenuController>();
        scoreHandler = GameObject.Find("Canvas/CountPanel").GetComponent<ScoreHandler>();
        playerCamera = transform.parent.GetChild(1).GetComponent<Camera>();

        shotCount = 0;
        lastValidPosition = transform.position;
        isMyTurn = playerIndex == 0;
        menuController.AddCountText(playerIndex, shotCount);

        Material ballMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ballMaterial.SetColor("_BaseColor", PlayerColor);
        ballMaterial.SetColor("_EmissionColor", PlayerColor);
        meshRenderer.material = ballMaterial;

        SetUpLineRenderers();
        CreateTrajectoryPoints();
    }

    /// <summary>
    /// Respawns a fallen ball, keeps its colour and turn glow right, and runs aiming.
    /// </summary>
    private void Update()
    {
        if (transform.position.y < -10) Respawn();

        Material material = meshRenderer.material;
        if (material.GetColor("_BaseColor") != PlayerColor)
        {
            material.SetColor("_BaseColor", PlayerColor);
            material.SetColor("_EmissionColor", PlayerColor);
        }
        material.SetFloat("_EmissionIntensity", isMyTurn ? 1f : 0f);

        if (isAiming) ProcessAim();
    }

    /// <summary>
    /// Stops a slow ball on flat ground and keeps a moving ball glued to slopes.
    /// </summary>
    private void FixedUpdate()
    {
        if (HasCompletedHole) return;

        Vector3 rayOrigin = transform.position + Vector3.up * 0.2f;
        bool didHit = Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 1.0f);

        float slopeAngle = didHit ? Vector3.Angle(hit.normal, Vector3.up) : 0f;
        bool isFlat = slopeAngle <= 10f;
        if (rb.linearVelocity.magnitude < stopVelocity && (!didHit || isFlat))
        {
            Stop();
            return;
        }

        if (!didHit) return;

        float ballRadius = sphereCollider.radius * transform.localScale.y;
        float targetY = hit.point.y + ballRadius;
        if (transform.position.y > targetY + 0.02f)
        {
            Vector3 pos = transform.position;
            pos.y = Mathf.Lerp(pos.y, targetY, 0.5f);
            transform.position = pos;
            rb.linearVelocity = Vector3.ProjectOnPlane(rb.linearVelocity, hit.normal);
        }
    }

    /// <summary>
    /// Stores the current position as the ball's start position.
    /// </summary>
    public void SaveStartPosition()
    {
        originalStartPosition = transform.position;
    }

    /// <summary>
    /// Lets the two balls collide only while both are still playing or both are done.
    /// </summary>
    public static void UpdateBallToBallCollision()
    {
        var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        if (players.Length != 2) return;
        var ballA = players[0];
        var ballB = players[1];
        bool allowCollision = ballA.HasCompletedHole == ballB.HasCompletedHole;

        Collider colliderA = ballA.GetComponent<Collider>();
        Collider colliderB = ballB.GetComponent<Collider>();
        if (colliderA != null && colliderB != null)
        {
            Physics.IgnoreCollision(colliderA, colliderB, !allowCollision);
        }
    }

    /// <summary>
    /// Sets up the aiming line and the power line.
    /// </summary>
    private void SetUpLineRenderers()
    {
        if (lineRenderer == null) lineRenderer = GetComponent<LineRenderer>();
        if (powerLineRenderer == null) powerLineRenderer = transform.Find("PowerLine")?.GetComponent<LineRenderer>();
        lineRenderer.enabled = false;
        powerLineRenderer.enabled = false;
        powerLineRenderer.numCapVertices = 10;
        powerLineRenderer.numCornerVertices = 10;
        powerLineRenderer.startWidth = transform.localScale.x;
        powerLineRenderer.endWidth = transform.localScale.x / 2f;
        powerLineRenderer.startColor = Color.white;
        powerLineRenderer.endColor = Color.white;
    }

    /// <summary>
    /// Creates the hidden, see-through dots that preview the shot path.
    /// </summary>
    private void CreateTrajectoryPoints()
    {
        for (int i = 0; i < dotCount; i++)
        {
            GameObject point = Instantiate(trajectoryPointPrefab, transform);
            point.transform.localScale = Vector3.one * 0.8f;
            point.GetComponent<MeshRenderer>().material = CreateTransparentMaterial(new Color(1, 1, 1, 0.36f));
            Collider collider = point.GetComponent<Collider>();
            if (collider != null) DestroyImmediate(collider);
            point.SetActive(false);
            trajectoryPoints.Add(point);
        }
    }

    /// <summary>
    /// Builds a transparent URP Lit material without shadows.
    /// </summary>
    /// <param name="color">Base colour, alpha included.</param>
    /// <returns>The new material.</returns>
    private static Material CreateTransparentMaterial(Color color)
    {
        Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetFloat("_WorkflowMode", 0);
        material.SetFloat("_Surface", 1);
        material.SetFloat("_Blend", 0);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetShaderPassEnabled("ShadowCaster", false);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.SetColor("_BaseColor", color);
        material.renderQueue = 3000;
        return material;
    }

    /// <summary>
    /// Resets the cursor when the mouse is over this ball and it can be aimed.
    /// </summary>
    private void OnMouseEnter()
    {
        if (!isAiming && isIdle && isMyTurn && IsMouseInPlayerScreen())
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }
    }

    /// <summary>
    /// Resets the cursor when the mouse leaves the ball outside of aiming.
    /// </summary>
    private void OnMouseExit()
    {
        if (!isAiming) Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }

    /// <summary>
    /// Starts aiming when the player clicks their own ball on their own half of the screen.
    /// </summary>
    private void OnMouseDown()
    {
        float normalizedMouseX = Input.mousePosition.x / Screen.width;
        if ((playerIndex == 0 && normalizedMouseX > 0.5f) ||
            (playerIndex == 1 && normalizedMouseX < 0.5f)) return;

        if (isMyTurn && !HasCompletedHole && shotCount < MAX_SHOTS && AreBothBallsStopped())
        {
            isAiming = true;
            currentPullPoint = transform.position;
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }
    }

    /// <summary>
    /// Updates the pull point and preview while aiming, and shoots on mouse release.
    /// </summary>
    private void ProcessAim()
    {
        if (!isAiming || !isIdle) return;

        Plane groundPlane = new Plane(Vector3.up, transform.position);
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        if (!groundPlane.Raycast(ray, out float enter)) return;

        currentPullPoint = ray.GetPoint(enter);
        currentPullPoint.y = transform.position.y;
        Vector3 pullVector = currentPullPoint - transform.position;
        float pullDistance = pullVector.magnitude;
        Vector3 shotDirection = -pullVector.normalized;

        if (pullDistance < MIN_PULL_DISTANCE)
        {
            HideAimVisuals();
        }
        else
        {
            float power = Mathf.Min(pullDistance, maxPullDistance);
            DrawLine(transform.position + (shotDirection * power * 1.8f));
        }

        if (!Input.GetMouseButtonUp(0)) return;

        if (pullDistance < MIN_PULL_DISTANCE)
        {
            isAiming = false;
            HideAimVisuals();
        }
        else
        {
            Shoot(shotDirection * Mathf.Min(pullDistance, maxPullDistance));
            var turnDisplay = FindFirstObjectByType<TurnDisplay>();
            if (turnDisplay != null) turnDisplay.UpdateTurnDisplay(playerIndex, true);
        }
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }

    /// <summary>
    /// Hides the power line and the trajectory dots.
    /// </summary>
    private void HideAimVisuals()
    {
        powerLineRenderer.enabled = false;
        foreach (var point in trajectoryPoints) point.SetActive(false);
    }

    /// <summary>
    /// Shows the predicted path as dots and draws the power line to the pull point.
    /// </summary>
    /// <param name="targetPoint">Where the shot is aimed.</param>
    private void DrawLine(Vector3 targetPoint)
    {
        Vector3 direction = targetPoint - transform.position;
        float totalDistance = direction.magnitude;
        if (totalDistance < 0.001f) return;
        direction /= totalDistance;
        List<Vector3> positions = CalculateTrajectory(direction, totalDistance);

        for (int i = 0; i < trajectoryPoints.Count; i++)
        {
            if (i < positions.Count)
            {
                trajectoryPoints[i].transform.position = positions[i];
                trajectoryPoints[i].SetActive(true);
            }
            else
            {
                trajectoryPoints[i].SetActive(false);
            }
        }

        float pullDistance = Vector3.Distance(transform.position, currentPullPoint);
        Color lineColor = pullDistance > maxPullDistance ? Color.red : PlayerColor;
        lineColor.a = 0.8f;

        powerLineRenderer.startColor = lineColor;
        powerLineRenderer.endColor = lineColor;
        powerLineRenderer.positionCount = 2;
        powerLineRenderer.SetPositions(new Vector3[] { transform.position, currentPullPoint });
        powerLineRenderer.enabled = true;
    }

    /// <summary>
    /// Simulates the shot in steps, bouncing off whatever the ray hits.
    /// </summary>
    /// <param name="direction">Normalized shot direction.</param>
    /// <param name="power">Shot power.</param>
    /// <returns>Points along the predicted path, starting at the ball.</returns>
    private List<Vector3> CalculateTrajectory(Vector3 direction, float power)
    {
        List<Vector3> bouncePositions = new List<Vector3>();
        Vector3 currentPos = transform.position;
        Vector3 currentVelocity = CalculateInitialVelocity(direction, power);
        bouncePositions.Add(currentPos);

        for (int i = 0; i < dotCount * 2 && bouncePositions.Count < dotCount; i++)
        {
            Vector3 nextPos = CalculateArcPoint(currentPos, currentVelocity, TRAJECTORY_TIME_STEP);
            Vector3 directionToNext = (nextPos - currentPos).normalized;
            float distanceToNext = Vector3.Distance(currentPos, nextPos);

            if (Physics.Raycast(currentPos, directionToNext, out RaycastHit hit, distanceToNext))
            {
                bouncePositions.Add(hit.point);
                currentVelocity = CalculateBounceVelocity(currentVelocity, hit.normal);
                currentPos = hit.point + hit.normal * 0.02f;
            }
            else
            {
                bouncePositions.Add(nextPos);
                currentPos = nextPos;
                currentVelocity += Physics.gravity * TRAJECTORY_TIME_STEP;
            }
        }
        return bouncePositions;
    }

    /// <summary>
    /// Bounce velocity from the current bounce strategy.
    /// </summary>
    /// <param name="incomingVelocity">Velocity before the hit.</param>
    /// <param name="normal">Surface normal at the hit.</param>
    /// <returns>Velocity after the bounce.</returns>
    private Vector3 CalculateBounceVelocity(Vector3 incomingVelocity, Vector3 normal)
    {
        return bounceStrategy.CalculateBounce(incomingVelocity, normal);
    }

    /// <summary>
    /// Flat launch velocity for a shot, scaled by the ball's mass.
    /// </summary>
    /// <param name="direction">Shot direction, the vertical part is ignored.</param>
    /// <param name="power">Shot power.</param>
    /// <returns>The launch velocity.</returns>
    private Vector3 CalculateInitialVelocity(Vector3 direction, float power)
    {
        Vector3 flatDirection = new Vector3(direction.x, 0f, direction.z).normalized;
        float powerMultiplier = SHOT_POWER / rb.mass / 2f;
        return flatDirection * power * powerMultiplier;
    }

    /// <summary>
    /// Position on a ballistic arc after the given time.
    /// </summary>
    /// <param name="start">Start position.</param>
    /// <param name="velocity">Start velocity.</param>
    /// <param name="time">Elapsed time in seconds.</param>
    /// <returns>The position on the arc.</returns>
    private Vector3 CalculateArcPoint(Vector3 start, Vector3 velocity, float time)
    {
        return start + velocity * time + 0.5f * Physics.gravity * time * time;
    }

    /// <summary>
    /// Fires the ball, counts the shot, records the score and passes the turn.
    /// </summary>
    /// <param name="shotVector">Shot direction scaled by power.</param>
    private void Shoot(Vector3 shotVector)
    {
        isAiming = false;
        HideAimVisuals();

        shotCount++;
        menuController.AddCountText(playerIndex, shotCount);

        if (menuController != null)
        {
            if (playerIndex == 0)
                menuController.orangeScores[menuController.currentHole] = shotCount;
            else
                menuController.greenScores[menuController.currentHole] = shotCount;
        }

        Vector3 direction;
        if (lastCalculatedTrajectory != null && lastCalculatedTrajectory.Count > 1)
        {
            direction = (lastCalculatedTrajectory[1] - lastCalculatedTrajectory[0]).normalized;
        }
        else
        {
            direction = shotVector.normalized;
        }
        Vector3 launchVelocity = CalculateInitialVelocity(direction, shotVector.magnitude);
        rb.AddForce(launchVelocity * speedMultiplier, ForceMode.Impulse);

        // A speed effect lasts for one shot only
        speedMultiplier = 1f;

        isIdle = false;
        SwapTurns();
    }

    /// <summary>
    /// Gives the turn to the next ball that is still in play.
    /// </summary>
    private void SwapTurns()
    {
        var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        int currentPlayerIdx = -1;
        for (int i = 0; i < players.Length; ++i)
        {
            if (players[i].isMyTurn)
            {
                currentPlayerIdx = i;
                break;
            }
        }

        foreach (var player in players) player.isMyTurn = false;
        int nextIdx = -1;
        for (int i = 1; i <= players.Length; ++i)
        {
            int testIdx = (currentPlayerIdx + i) % players.Length;
            var candidate = players[testIdx];
            if (!candidate.HasCompletedHole && candidate.ShotCount < MAX_SHOTS)
            {
                nextIdx = testIdx;
                break;
            }
        }
        if (nextIdx == -1) return;

        players[nextIdx].isMyTurn = true;
        var turnDisplay = FindFirstObjectByType<TurnDisplay>();
        if (turnDisplay != null && isIdle) turnDisplay.UpdateTurnDisplay(players[nextIdx].playerIndex, !AreBothBallsStopped());
    }

    /// <summary>
    /// Stops the ball, remembers a safe respawn spot, and checks the turn once both balls rest.
    /// </summary>
    private void Stop()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        isIdle = true;
        if (IsGrounded()) lastValidPosition = transform.position;
        if (AreBothBallsStopped()) CheckLoseOrNextTurn();
    }

    /// <summary>
    /// Ends the hole when nobody can still finish it, otherwise passes the turn.
    /// </summary>
    private void CheckLoseOrNextTurn()
    {
        VortexHole hole = FindFirstObjectByType<VortexHole>();
        if (hole == null || hole.HasSomeoneWon) return;

        PlayerController[] players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        bool allPlayersExceededShots = players.All(p => p.ShotCount >= MAX_SHOTS);
        if (allPlayersExceededShots && !IsAnyBallInHole(hole, players))
        {
            EndGame();
            return;
        }

        bool oneInHole = players.Any(p => p.HasCompletedHole);
        bool oneOutOfShots = players.Any(p => !p.HasCompletedHole && p.ShotCount >= MAX_SHOTS);
        if (oneInHole && oneOutOfShots)
        {
            EndGame();
        }
        else
        {
            SwapTurns();
        }
    }

    /// <summary>
    /// Whether any ball overlaps the hole's collider.
    /// </summary>
    /// <param name="hole">The hole to test.</param>
    /// <param name="players">All balls.</param>
    /// <returns>True if a ball is inside the hole.</returns>
    private static bool IsAnyBallInHole(VortexHole hole, PlayerController[] players)
    {
        if (!(hole.gameObject.GetComponent<Collider>() is Collider holeCollider)) return false;

        foreach (var player in players)
        {
            if (Physics.ComputePenetration(
                player.GetComponent<Collider>(),
                player.transform.position,
                player.transform.rotation,
                holeCollider,
                holeCollider.transform.position,
                holeCollider.transform.rotation,
                out Vector3 direction,
                out float distance))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Opens the end-of-hole screen and hides every ball.
    /// </summary>
    private void EndGame()
    {
        GetMenuController().FinishGame();
        foreach (var player in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
        {
            player.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Opens the scoreboard once every ball is in the hole or out of shots.
    /// </summary>
    private void CheckShowScoreboard()
    {
        var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        bool allDone = players.All(p => p.HasCompletedHole || p.shotCount >= MAX_SHOTS);
        if (allDone) GetMenuController().FinishGame();
    }

    /// <summary>
    /// The scene's MenuController, looked up again if the cached one is gone.
    /// </summary>
    /// <returns>The MenuController on the Canvas.</returns>
    private MenuController GetMenuController()
    {
        if (menuController == null)
            menuController = GameObject.Find("Canvas").GetComponent<MenuController>();
        return menuController;
    }

    /// <summary>
    /// Whether both balls still in play have come to rest.
    /// </summary>
    /// <returns>True if no ball in play is moving.</returns>
    private bool AreBothBallsStopped()
    {
        PlayerController[] players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        if (players == null || players.Length == 0) return false;

        var validPlayers = players.Where(player => player != null && player.rb != null && !player.HasCompletedHole && player.shotCount < MAX_SHOTS);
        if (!validPlayers.Any()) return true;
        return validPlayers.All(player => player.rb.linearVelocity.magnitude < stopVelocity);
    }

    /// <summary>
    /// Whether the mouse is on this player's half of the split screen and the balls are at rest.
    /// </summary>
    /// <returns>True if this player may interact now.</returns>
    private bool IsMouseInPlayerScreen()
    {
        if (!AreBothBallsStopped()) return false;
        float normalizedMouseX = Input.mousePosition.x / Screen.width;
        return playerIndex == 0 ? normalizedMouseX < 0.5f : normalizedMouseX >= 0.5f;
    }

    /// <summary>
    /// Whether there is ground right below the ball.
    /// </summary>
    /// <returns>True if grounded.</returns>
    private bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, 0.6f);
    }

    /// <summary>
    /// Marks the hole as done when the ball enters it and fades the ball out.
    /// </summary>
    /// <param name="other">The trigger entered.</param>
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Hole") || HasCompletedHole) return;

        HasCompletedHole = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        if (meshRenderer != null)
        {
            var mat = meshRenderer.material;
            Color c = mat.color;
            c.a = 128f / 255f;
            mat.color = c;
            mat.SetFloat("_Surface", 1);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
        }
        UpdateBallToBallCollision();
        CheckShowScoreboard();
    }

    /// <summary>
    /// Pushes the other ball on a ball hit, and gives walls an extra bounce.
    /// </summary>
    /// <param name="collision">The collision data.</param>
    private void OnCollisionEnter(Collision collision)
    {
        var otherPlayer = collision.gameObject.GetComponent<PlayerController>();
        if (otherPlayer != null && !HasCompletedHole && !otherPlayer.HasCompletedHole)
        {
            HandleBallHit(otherPlayer);
            return;
        }

        if (rb.linearVelocity.magnitude <= MIN_BOUNCE_SPEED) return;

        foreach (var contact in collision.contacts)
        {
            Vector3 normal = contact.normal;
            Vector3 flatNormal = new Vector3(normal.x, 0f, normal.z);
            float flatNormalMag = flatNormal.magnitude;
            if (flatNormalMag <= 0.4f || Mathf.Abs(normal.y) >= 0.5f) continue;

            Vector3 flatNormalNorm = flatNormal.normalized;
            Vector3 flatVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            if (Vector3.Dot(flatVelocity.normalized, flatNormalNorm) <= 0f) continue;

            Vector3 bounceVelocity = Vector3.Reflect(flatVelocity, flatNormalNorm) * WALL_BOUNCE_MULTIPLIER;
            rb.linearVelocity = new Vector3(bounceVelocity.x, 0f, bounceVelocity.z);
            rb.position += flatNormalNorm * 0.02f;
            return;
        }
    }

    /// <summary>
    /// Pushes the other ball away and, after the first two hits, puts both balls back on their spots once.
    /// </summary>
    /// <param name="otherPlayer">The ball that was hit.</param>
    private void HandleBallHit(PlayerController otherPlayer)
    {
        Vector3 dir = (otherPlayer.transform.position - transform.position).normalized;
        float force = rb.linearVelocity.magnitude * 0.08f;
        otherPlayer.Rb.AddForce(dir * force, ForceMode.Impulse);
        rb.linearVelocity = rb.linearVelocity * 0.06f;
        firstKickCount++;
        if (firstKickCount < 2 || hasFirstKickRepositioned) return;

        var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        if (players.Length >= 2)
        {
            players[0].transform.position = new Vector3(-2f, 0.5f, 0f);
            players[1].transform.position = new Vector3(2f, 0.5f, 0f);
            players[0].Rb.linearVelocity = Vector3.zero;
            players[0].Rb.angularVelocity = Vector3.zero;
            players[1].Rb.linearVelocity = Vector3.zero;
            players[1].Rb.angularVelocity = Vector3.zero;
        }
        hasFirstKickRepositioned = true;
    }

    /// <summary>
    /// Puts a fallen ball back on its last safe spot.
    /// </summary>
    private void Respawn()
    {
        pop.Play();
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.Sleep();
        transform.position = lastValidPosition;
    }
}
