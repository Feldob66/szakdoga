using UnityEngine;
using TMPro;

/// <summary>
/// Fills the scoreboard with each player's shots per hole and their totals.
/// </summary>
public class ScoreHandler : MonoBehaviour
{
    public const int HOLE_COUNT = 9;

    public int[] orangeScores = new int[HOLE_COUNT];
    public int[] greenScores = new int[HOLE_COUNT];

    public TMP_Text[] orangeFields;
    public TMP_Text[] greenFields;
    public TMP_Text orangeTotalField;
    public TMP_Text greenTotalField;

    public int currentHole = 0;

    /// <summary>
    /// Copies both players' scores and sets the active hole.
    /// </summary>
    /// <param name="orange">Orange's shots per hole.</param>
    /// <param name="green">Green's shots per hole.</param>
    /// <param name="holeActive">Index of the hole being played.</param>
    public void SetScoreArrays(int[] orange, int[] green, int holeActive)
    {
        for (int i = 0; i < HOLE_COUNT; i++)
        {
            orangeScores[i] = orange[i];
            greenScores[i] = green[i];
        }
        currentHole = holeActive;
    }

    /// <summary>
    /// Sets one player's shots for a hole and refreshes the board.
    /// </summary>
    /// <param name="playerIndex">0 for orange, 1 for green.</param>
    /// <param name="hole">Hole index.</param>
    /// <param name="shots">Shots taken.</param>
    public void UpdateScore(int playerIndex, int hole, int shots)
    {
        if (playerIndex == 0)
            orangeScores[hole] = shots;
        else
            greenScores[hole] = shots;

        UpdateScoreboard();
    }

    /// <summary>
    /// Writes every hole's score and both totals to the board.
    /// </summary>
    public void UpdateScoreboard()
    {
        int orangeSum = 0;
        int greenSum = 0;
        for (int i = 0; i < HOLE_COUNT; i++)
        {
            SetHoleField(orangeFields, i, orangeScores[i]);
            SetHoleField(greenFields, i, greenScores[i]);
            orangeSum += orangeScores[i];
            greenSum += greenScores[i];
        }
        if (orangeTotalField != null) orangeTotalField.text = orangeSum.ToString();
        if (greenTotalField != null) greenTotalField.text = greenSum.ToString();
    }

    /// <summary>
    /// Writes one hole's score. Holes not played yet stay empty.
    /// </summary>
    /// <param name="fields">The player's score fields.</param>
    /// <param name="hole">Hole index.</param>
    /// <param name="score">Shots on that hole.</param>
    private void SetHoleField(TMP_Text[] fields, int hole, int score)
    {
        if (fields == null || fields.Length <= hole) return;

        if (score == 0 && hole != currentHole)
            fields[hole].text = "";
        else
            fields[hole].text = score.ToString();
    }
}
