using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menus, pause, scoreboard and the between-holes pick phase (effects and map expansions).
/// </summary>
public class MenuController : MonoBehaviour
{
    public static Vector3 PLAYER1_SPAWN_POS = new Vector3(2f, 0.5f, 0f);
    public static Vector3 PLAYER2_SPAWN_POS = new Vector3(-2f, 0.5f, 0f);
    public static readonly Vector3 BALL_DEFAULT_SCALE = new Vector3(0.5f, 0.5f, 0.5f);
    private const int LAST_HOLE = ScoreHandler.HOLE_COUNT - 1;

    public GameObject mainPanel;
    public GameObject rulesPanel;
    public GameObject endPanel;
    public Text[] countText;
    public GameObject[] pauseUI;
    public GameObject countPanel;
    public GameObject scoreboardPanel;
    public ScoreHandler scoreHandler;
    public int[] orangeScores = new int[ScoreHandler.HOLE_COUNT];
    public int[] greenScores = new int[ScoreHandler.HOLE_COUNT];
    public int currentHole = 0;
    public GameObject nextHoleButton;
    public float stopVelocity = 0.08f;
    public GameObject effectPreviewBall;
    public Vector3 startPreviewPosition = new Vector3(1200f, 1000f, 1000f);
    public Vector3 endPreviewPosition = new Vector3(1400f, 1000f, 1000f);
    public GameObject[] strategicButtons;
    public List<string> EffectsOrCurses = new List<string> {
        "No Change",
        "Speed 0.5x", "Speed 0.75x", "Speed 1.5x", "Speed 2x"
    };

    private struct ExpansionChoice { public MapBuilder.ExpansionMode mode; public int index; }

    private static bool isFirstLoad = true;
    private readonly List<ExpansionChoice> pendingMapChanges = new List<ExpansionChoice>();
    private readonly Dictionary<int, List<string>> activeEffects = new Dictionary<int, List<string>>() { { 0, new List<string>() }, { 1, new List<string>() } };
    private GameObject startPreviewObject;
    private GameObject endPreviewObject;
    private int strategicPickCount = 0;
    private int chooserStep = 0;
    private int currentChooserIndex = 0;
    private bool inStrategicPhase = false;
    private int lastPickerWas = 1;
    private int effectTargetPlayerIndex = 0;
    private string rolledEffect;
    private MapBuilder.ExpansionMode rolledExpansionStart;
    private MapBuilder.ExpansionMode rolledExpansionEnd;
    private int lastRenderedPlayer = -1;
    private bool lastRenderedWaiting = false;

    /// <summary>
    /// Sends the first load of the game to the main menu scene.
    /// </summary>
    private void Awake()
    {
        if (isFirstLoad && SceneManager.GetActiveScene().buildIndex != 0)
        {
            isFirstLoad = false;
            SceneManager.LoadScene(0);
            return;
        }
        isFirstLoad = false;
    }

    /// <summary>
    /// Hides the end panel, shows whose turn it is and rolls the first pick options.
    /// </summary>
    private void Start()
    {
        if (endPanel != null)
        {
            endPanel.SetActive(false);
            endPanel.transform.GetChild(0).GetComponent<Text>().text = "";
        }
        Time.timeScale = 1f;

        var turnDisplay = Object.FindFirstObjectByType<TurnDisplay>(FindObjectsInactive.Include);
        if (turnDisplay != null)
        {
            turnDisplay.gameObject.SetActive(true);
            var current = FindObjectsByType<PlayerController>(FindObjectsSortMode.None).FirstOrDefault(p => p.isMyTurn);
            if (current != null) turnDisplay.UpdateTurnDisplay(current.playerIndex, !AreBothBallsStopped());
        }
        RerollOptions();
    }

    /// <summary>
    /// Refreshes the turn display when the turn or the waiting state changes.
    /// </summary>
    private void Update()
    {
        // The pick phase shows the chooser instead
        if (inStrategicPhase) return;

        var turnDisplay = Object.FindFirstObjectByType<TurnDisplay>();
        if (turnDisplay == null) return;
        var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        PlayerController current = players.FirstOrDefault(p => p.isMyTurn);
        if (current == null) return;
        bool waiting = !AreBothBallsStopped();
        if (current.playerIndex != lastRenderedPlayer || waiting != lastRenderedWaiting)
        {
            turnDisplay.UpdateTurnDisplay(current.playerIndex, waiting);
            lastRenderedPlayer = current.playerIndex;
            lastRenderedWaiting = waiting;
        }
    }

    /// <summary>
    /// Whether every ball still in play has come to rest.
    /// </summary>
    /// <returns>True if no ball in play is moving.</returns>
    public bool AreBothBallsStopped()
    {
        var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        if (players == null || players.Length == 0) return false;

        var validPlayers = players.Where(player => player != null && player.Rb != null && !player.HasCompletedHole && player.shotCount < PlayerController.MAX_SHOTS);
        if (!validPlayers.Any()) return true;
        return validPlayers.All(player => player.Rb.linearVelocity.magnitude < stopVelocity);
    }

    /// <summary>
    /// Goes back from the rules panel to the main panel.
    /// </summary>
    public void ReturnFromRules()
    {
        if (rulesPanel != null) rulesPanel.SetActive(false);
        if (mainPanel != null) mainPanel.SetActive(true);
    }

    /// <summary>
    /// Opens the rules panel in place of the main panel.
    /// </summary>
    public void ShowRules()
    {
        if (mainPanel != null) mainPanel.SetActive(false);
        if (rulesPanel != null) rulesPanel.SetActive(true);
    }

    /// <summary>
    /// Loads a scene by build index, unpausing first.
    /// </summary>
    /// <param name="level">Build index of the scene.</param>
    public void TransitionScene(int level)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(level);
    }

    /// <summary>
    /// Pauses the game and shows the scoreboard.
    /// </summary>
    public void Pause()
    {
        if (pauseUI == null || pauseUI.Length < 2) return;
        Time.timeScale = 0;
        pauseUI[0].SetActive(false);
        pauseUI[1].SetActive(true);
        ShowScoreboardPanel();
    }

    /// <summary>
    /// Resumes the game and hides the scoreboard unless the end panel is open.
    /// </summary>
    public void UnPause()
    {
        if (pauseUI == null || pauseUI.Length < 2) return;
        Time.timeScale = 1;
        pauseUI[0].SetActive(true);
        pauseUI[1].SetActive(false);

        if (scoreboardPanel != null && (endPanel == null || !endPanel.activeSelf))
            scoreboardPanel.SetActive(false);
    }

    /// <summary>
    /// Shows the end-of-hole panel, or the final result after the last hole.
    /// </summary>
    public void FinishGame()
    {
        if (nextHoleButton != null && currentHole == LAST_HOLE)
            nextHoleButton.SetActive(false);
        if (endPanel == null) return;

        endPanel.SetActive(true);
        ShowScoreboardPanel();
        if (countPanel != null)
            countPanel.SetActive(false);

        string scoreboardText;
        if (currentHole == LAST_HOLE)
        {
            var turnDisplay = Object.FindFirstObjectByType<TurnDisplay>();
            if (turnDisplay != null) turnDisplay.gameObject.SetActive(false);
            scoreboardText = GetWinnerText();
        }
        else
        {
            scoreboardText = $"End of Hole #{currentHole + 1}\n\nCurrent Scores:";
            StartStrategicPhase();
        }

        var finalText = endPanel.transform.Find("FinalText")?.GetComponent<Text>();
        if (finalText != null) finalText.text = scoreboardText;
    }

    /// <summary>
    /// Final result line. Fewer shots wins.
    /// </summary>
    /// <returns>The winner text for the end panel.</returns>
    private string GetWinnerText()
    {
        int orangeTotal = orangeScores.Sum();
        int greenTotal = greenScores.Sum();
        if (orangeTotal > greenTotal) return "Winner Green\n\nFinal Scores:";
        if (greenTotal > orangeTotal) return "Winner Orange\n\nFinal Scores:";
        return "No clear Winner - Tie\n\nFinal Scores:";
    }

    /// <summary>
    /// Shows the scoreboard with the current scores.
    /// </summary>
    public void ShowScoreboardPanel()
    {
        if (scoreboardPanel != null)
            scoreboardPanel.SetActive(true);
        if (scoreHandler != null)
        {
            scoreHandler.SetScoreArrays(orangeScores, greenScores, currentHole);
            scoreHandler.UpdateScoreboard();
        }
    }

    /// <summary>
    /// Updates a player's shot counter on screen.
    /// </summary>
    /// <param name="playerIndex">0 for orange, 1 for green.</param>
    /// <param name="count">Shots taken on this hole.</param>
    public void AddCountText(int playerIndex, int count)
    {
        if (countText != null && playerIndex < countText.Length)
            countText[playerIndex].text = "Shots: " + count.ToString();
    }

    /// <summary>
    /// Starts the next hole and rolls new pick options.
    /// </summary>
    public void StartNextHole()
    {
        StartCoroutine(StartNextHoleRoutine());
        RerollOptions();
    }

    /// <summary>
    /// Resets both balls for the next hole. The ball with more shots starts.
    /// </summary>
    /// <returns>Coroutine steps.</returns>
    private IEnumerator StartNextHoleRoutine()
    {
        if (scoreboardPanel != null)
            scoreboardPanel.SetActive(false);
        if (countPanel != null)
            countPanel.SetActive(true);

        var vortexHole = Object.FindFirstObjectByType<VortexHole>();
        Collider vortexCollider = null;
        if (vortexHole != null)
        {
            vortexCollider = vortexHole.GetComponent<Collider>();
            if (vortexCollider != null)
                vortexCollider.enabled = false;
            vortexHole.HasSomeoneWon = false;
        }

        yield return new WaitForFixedUpdate();
        var allPlayers = Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        if (allPlayers.Length >= 2)
        {
            allPlayers[0].transform.position = PLAYER1_SPAWN_POS;
            allPlayers[1].transform.position = PLAYER2_SPAWN_POS;
        }
        int starterIndex = GetNextHoleStarter(allPlayers[0], allPlayers[1]);

        for (int i = 0; i < allPlayers.Length; ++i)
        {
            var player = allPlayers[i];
            var rb = player.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            player.shotCount = 0;
            player.HasCompletedHole = false;
            player.isMyTurn = i == starterIndex;
            if (!player.gameObject.activeSelf)
                player.gameObject.SetActive(true);

            player.transform.localScale = BALL_DEFAULT_SCALE;
        }
        // Effects last for one hole, so they are applied and then cleared
        ApplyStoredEffects();

        yield return new WaitForSecondsRealtime(0.08f);
        if (vortexCollider != null)
            vortexCollider.enabled = true;
        var turnDisplay = Object.FindFirstObjectByType<TurnDisplay>();
        if (turnDisplay != null)
            turnDisplay.UpdateTurnDisplay(starterIndex, !AreBothBallsStopped());
        if (endPanel != null)
            endPanel.SetActive(false);
        AddCountText(0, 0);
        AddCountText(1, 0);
        currentHole++;
        if (scoreHandler != null)
            scoreHandler.currentHole = currentHole;
    }

    /// <summary>
    /// Index of the ball that starts the next hole: more shots first, on a tie the one whose turn it was.
    /// </summary>
    /// <param name="first">The first ball found.</param>
    /// <param name="second">The second ball found.</param>
    /// <returns>0 or 1.</returns>
    private static int GetNextHoleStarter(PlayerController first, PlayerController second)
    {
        if (first.shotCount > second.shotCount) return 0;
        if (second.shotCount > first.shotCount) return 1;
        if (first.isMyTurn) return 0;
        return 1;
    }

    /// <summary>
    /// Starts the between-holes pick phase with the leading player choosing first.
    /// </summary>
    public void StartStrategicPhase()
    {
        inStrategicPhase = true;
        chooserStep = 0;
        strategicPickCount = 0;
        pendingMapChanges.Clear();
        currentChooserIndex = GetCurrentChooserByScore();
        ShowStrategicPhaseUI(true);
        RerollOptions();
        var turnDisplay = Object.FindFirstObjectByType<TurnDisplay>();
        if (turnDisplay != null)
            turnDisplay.SetChooser(currentChooserIndex);

        var vortexHole = Object.FindFirstObjectByType<VortexHole>();
        if (vortexHole != null)
        {
            var collider = vortexHole.GetComponent<Collider>();
            if (collider != null) collider.enabled = false;
            vortexHole.HasSomeoneWon = false;
        }
    }

    /// <summary>
    /// Who picks first: the player with more shots, alternating on a tie.
    /// </summary>
    /// <returns>0 for orange, 1 for green.</returns>
    private int GetCurrentChooserByScore()
    {
        int orange = orangeScores.Sum();
        int green = greenScores.Sum();
        if (orange > green) return 0;
        if (green > orange) return 1;
        lastPickerWas = (lastPickerWas + 1) % 2;
        return lastPickerWas;
    }

    /// <summary>
    /// Rolls a new effect and two map expansions, then updates the buttons and previews.
    /// </summary>
    public void RerollOptions()
    {
        rolledEffect = EffectsOrCurses[Random.Range(0, EffectsOrCurses.Count)];
        effectTargetPlayerIndex = Random.Range(0, 2);
        var mapBuilder = Object.FindFirstObjectByType<MapBuilder>();
        if (mapBuilder != null)
        {
            mapBuilder.PickRandomExpansionModes();
            rolledExpansionStart = mapBuilder.expandStart;
            rolledExpansionEnd = mapBuilder.expandEnd;
        }
        if (strategicButtons != null && strategicButtons.Length >= 3)
        {
            string target = effectTargetPlayerIndex == 0 ? "Orange" : "Green";
            strategicButtons[0].GetComponentInChildren<TMP_Text>().text = $"{rolledEffect} for {target}";
            strategicButtons[1].GetComponentInChildren<TMP_Text>().text = $"{rolledExpansionStart} at start";
            strategicButtons[2].GetComponentInChildren<TMP_Text>().text = $"{rolledExpansionEnd} at end";
        }
        if (startPreviewObject != null)
            Destroy(startPreviewObject);
        if (endPreviewObject != null)
            Destroy(endPreviewObject);

        if (mapBuilder == null) return;

        UpdateEffectPreviewBall();
        GameObject startPrefab = mapBuilder.GetPrefab(rolledExpansionStart);
        GameObject endPrefab = mapBuilder.GetPrefab(rolledExpansionEnd);
        if (startPrefab != null) startPreviewObject = Instantiate(startPrefab, startPreviewPosition, Quaternion.identity);
        if (endPrefab != null) endPreviewObject = Instantiate(endPrefab, endPreviewPosition, Quaternion.identity);
    }

    /// <summary>
    /// Colours and scales the preview ball for the player the rolled effect targets.
    /// </summary>
    private void UpdateEffectPreviewBall()
    {
        if (effectPreviewBall == null) return;

        var rend = effectPreviewBall.GetComponent<MeshRenderer>();
        if (rend != null) rend.material.color = GetPlayerColor(effectTargetPlayerIndex);

        float previewScale = 1f;
        foreach (var eff in activeEffects[effectTargetPlayerIndex])
        {
            if (eff.StartsWith("Growth")) previewScale *= ParseMultiplier(eff);
            else if (eff.StartsWith("Shrink")) previewScale /= ParseMultiplier(eff);
        }
        effectPreviewBall.transform.localScale = BALL_DEFAULT_SCALE * previewScale;
    }

    /// <summary>
    /// Button handler for the effect option.
    /// </summary>
    public void Option1Button() { HandleStrategicPick(1); }

    /// <summary>
    /// Button handler for the start expansion option.
    /// </summary>
    public void Option2Button() { HandleStrategicPick(2); }

    /// <summary>
    /// Button handler for the end expansion option.
    /// </summary>
    public void Option3Button() { HandleStrategicPick(3); }

    /// <summary>
    /// Applies one pick. After the second pick the map changes and the next hole starts.
    /// </summary>
    /// <param name="option">1 effect, 2 start expansion, 3 end expansion.</param>
    private void HandleStrategicPick(int option)
    {
        strategicPickCount++;
        if (option == 1)
        {
            PickEffect();
        }
        else if (option == 2)
        {
            pendingMapChanges.Add(new ExpansionChoice { mode = rolledExpansionStart, index = 0 });
        }
        else if (option == 3)
        {
            var mapBuilder = Object.FindFirstObjectByType<MapBuilder>();
            int currentEndIdx = mapBuilder != null ? mapBuilder.GetEndIndex() : 0;
            int safeIdx = Mathf.Max(0, currentEndIdx - 1);
            pendingMapChanges.Add(new ExpansionChoice { mode = rolledExpansionEnd, index = safeIdx });
        }

        if (chooserStep == 0)
        {
            chooserStep = 1;
            currentChooserIndex = 1 - currentChooserIndex;
            RerollOptions();
            var turnDisplay = Object.FindFirstObjectByType<TurnDisplay>();
            if (turnDisplay != null) turnDisplay.SetChooser(currentChooserIndex);
        }
        else
        {
            ShowStrategicPhaseUI(false);
            ApplyPendingExpansions();
            ApplyStoredEffects();
            inStrategicPhase = false;
            StartNextHole();
        }
    }

    /// <summary>
    /// The effect pick: clears the target's effects and recolours their ball as a cue.
    /// </summary>
    private void PickEffect()
    {
        activeEffects[effectTargetPlayerIndex].Clear();

        var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        if (players.Length <= effectTargetPlayerIndex || players[effectTargetPlayerIndex] == null) return;

        var meshRenderer = players[effectTargetPlayerIndex].GetComponent<MeshRenderer>();
        if (meshRenderer != null) meshRenderer.material.color = GetPlayerColor(effectTargetPlayerIndex);
    }

    /// <summary>
    /// Inserts the picked expansion tiles into the map.
    /// </summary>
    private void ApplyPendingExpansions()
    {
        var mapBuilder = Object.FindFirstObjectByType<MapBuilder>();
        if (mapBuilder != null)
        {
            foreach (var choice in pendingMapChanges)
            {
                mapBuilder.troubleTestMode = choice.mode;
                mapBuilder.insertIndex = choice.index;
                mapBuilder.InsertTileAndShiftForward();
            }
        }
        pendingMapChanges.Clear();
    }

    /// <summary>
    /// Turns stored speed effects into each ball's speed multiplier, then clears them.
    /// </summary>
    private void ApplyStoredEffects()
    {
        var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (var kv in activeEffects)
        {
            int idx = kv.Key;
            float cumulativeSpeed = 1f;
            foreach (var eff in kv.Value)
            {
                if (eff.StartsWith("Speed"))
                    cumulativeSpeed *= ParseMultiplier(eff);
            }
            if (players.Length > idx && players[idx] != null)
            {
                if (players[idx].GetComponent<Rigidbody>() != null && cumulativeSpeed != 1f)
                    players[idx].speedMultiplier = cumulativeSpeed;
            }
            kv.Value.Clear();
        }
    }

    /// <summary>
    /// Reads the multiplier from an effect name such as "Speed 1.5x".
    /// </summary>
    /// <param name="effect">Effect name.</param>
    /// <returns>The multiplier, or 1 if it can't be read.</returns>
    private float ParseMultiplier(string effect)
    {
        string[] parts = effect.Split(' ');
        if (parts.Length < 2) return 1f;
        string xpart = parts[1].TrimEnd('x', 'X');
        return float.TryParse(xpart, out float val) ? val : 1f;
    }

    /// <summary>
    /// Shows or hides the pick buttons.
    /// </summary>
    /// <param name="show">True to show.</param>
    private void ShowStrategicPhaseUI(bool show)
    {
        if (strategicButtons == null) return;
        foreach (var btn in strategicButtons)
            if (btn != null) btn.SetActive(show);
    }

    /// <summary>
    /// A player's ball colour.
    /// </summary>
    /// <param name="playerIndex">0 for orange, 1 for green.</param>
    /// <returns>The colour.</returns>
    private static Color GetPlayerColor(int playerIndex)
    {
        return playerIndex == 0 ? PlayerController.PLAYER_1_COLOR : PlayerController.PLAYER_2_COLOR;
    }

    /// <summary>
    /// Quits the game, or stops play mode in the editor.
    /// </summary>
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
