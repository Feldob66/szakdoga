using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// The banner that shows whose turn it is, or who is picking between holes.
/// </summary>
public class TurnDisplay : MonoBehaviour
{
    public Image innerImage;
    public TMP_Text turnText;
    [Tooltip("Optional. Shown while the balls are still rolling.")]
    public Image innerImageShadow;

    public Color orangeColor = new Color(1f, 0.5f, 0f);  // #FF8000
    public Color greenColor = new Color(0f, 0.8f, 0.2f); // #00CC33

    /// <summary>
    /// Shows whose turn it is, with a marker while the balls are still rolling.
    /// </summary>
    /// <param name="currentPlayerIndex">0 for orange, 1 for green.</param>
    /// <param name="waitingForBalls">True while a ball is still moving.</param>
    public void UpdateTurnDisplay(int currentPlayerIndex, bool waitingForBalls)
    {
        if (!HasReferences()) return;

        if (innerImageShadow != null)
            innerImageShadow.gameObject.SetActive(waitingForBalls);

        string suffix = waitingForBalls ? " II" : "";
        if (currentPlayerIndex == 0)
        {
            innerImage.color = orangeColor;
            turnText.text = "Orange's turn" + suffix;
        }
        else
        {
            innerImage.color = greenColor;
            turnText.text = "Green's turn" + suffix;
        }
    }

    /// <summary>
    /// Shows which player is picking in the between-holes phase.
    /// </summary>
    /// <param name="chooserIndex">0 for orange, 1 for green.</param>
    public void SetChooser(int chooserIndex)
    {
        if (!HasReferences()) return;

        if (chooserIndex == 0)
        {
            innerImage.color = orangeColor;
            turnText.text = "Orange is deciding...";
        }
        else
        {
            innerImage.color = greenColor;
            turnText.text = "Green is deciding...";
        }

        if (innerImageShadow != null)
            innerImageShadow.gameObject.SetActive(false);
    }

    /// <summary>
    /// Checks that the image and text are assigned, and logs an error if not.
    /// </summary>
    /// <returns>True if both are set.</returns>
    private bool HasReferences()
    {
        if (innerImage != null && turnText != null) return true;

        Debug.LogError("TurnDisplay references not set! Assign InnerImage and TurnText in inspector.");
        return false;
    }
}
