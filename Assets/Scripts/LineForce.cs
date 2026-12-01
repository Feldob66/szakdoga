using UnityEngine;

/// <summary>
/// Early single-ball prototype of drag-to-shoot. No scene or prefab uses it any more, PlayerController replaced it.
/// </summary>
public class LineForce : MonoBehaviour
{
    [SerializeField] private LineRenderer lineRenderer;
    [SerializeField] private float stopVelocity = 0.05f;
    [SerializeField] private float shotPower = 150f;

    private bool isIdle;
    private bool isAiming;
    private new Rigidbody rigidbody;

    /// <summary>
    /// Caches the rigidbody and hides the aiming line.
    /// </summary>
    private void Awake()
    {
        rigidbody = GetComponent<Rigidbody>();
        isAiming = false;
        lineRenderer.enabled = false;
    }

    /// <summary>
    /// Falls back to a LineRenderer on the same object and keeps it hidden.
    /// </summary>
    private void Start()
    {
        if (lineRenderer == null)
        {
            lineRenderer = GetComponent<LineRenderer>();
        }
        lineRenderer.enabled = false;
    }

    /// <summary>
    /// Starts aiming if the ball is at rest.
    /// </summary>
    private void OnMouseDown()
    {
        if (isIdle)
        {
            isAiming = true;
        }
    }

    /// <summary>
    /// Stops a slow ball and runs aiming.
    /// </summary>
    private void FixedUpdate()
    {
        if (rigidbody.linearVelocity.magnitude < stopVelocity)
        {
            Stop();
        }

        ProcessAim();
    }

    /// <summary>
    /// Draws the aiming line to the mouse point and shoots on release.
    /// </summary>
    private void ProcessAim()
    {
        if (!isAiming || !isIdle) return;

        Vector3? worldPoint = CastMouseClickRay();
        if (!worldPoint.HasValue)
        {
            lineRenderer.enabled = false;
            return;
        }

        DrawLine(worldPoint.Value);
        if (Input.GetMouseButtonUp(0))
        {
            Shoot(worldPoint.Value);
        }
    }

    /// <summary>
    /// Pushes the ball toward the point, harder the farther the point is.
    /// </summary>
    /// <param name="worldPoint">The aimed point.</param>
    private void Shoot(Vector3 worldPoint)
    {
        isAiming = false;
        lineRenderer.enabled = false;

        Vector3 horizontalWorldPoint = new Vector3(worldPoint.x, transform.position.y, worldPoint.z);
        Vector3 direction = (horizontalWorldPoint - transform.position).normalized;
        float strength = Vector3.Distance(horizontalWorldPoint, transform.position);
        rigidbody.AddForce(direction * strength * shotPower);

        isIdle = false;
    }

    /// <summary>
    /// Stops the ball and allows aiming again.
    /// </summary>
    private void Stop()
    {
        rigidbody.linearVelocity = Vector3.zero;
        rigidbody.angularVelocity = Vector3.zero;
        isIdle = true;
    }

    /// <summary>
    /// Shows the aiming line from the ball to the point.
    /// </summary>
    /// <param name="worldPoint">The aimed point.</param>
    private void DrawLine(Vector3 worldPoint)
    {
        lineRenderer.SetPositions(new Vector3[] { transform.position, worldPoint });
        lineRenderer.enabled = true;
    }

    /// <summary>
    /// Where the mouse ray hits the world.
    /// </summary>
    /// <returns>The hit point, or null if nothing was hit.</returns>
    private Vector3? CastMouseClickRay()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            return hit.point;
        }
        return null;
    }
}
