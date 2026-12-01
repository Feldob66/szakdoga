using UnityEngine;

/// <summary>
/// Pulls balls inside the hole's trigger toward its centre until someone has won.
/// </summary>
public class VortexHole : MonoBehaviour
{
    [SerializeField] private float vortexForce = 10f;
    public bool HasSomeoneWon { get; set; }

    /// <summary>
    /// Clears the win flag.
    /// </summary>
    private void Start()
    {
        HasSomeoneWon = false;
    }

    /// <summary>
    /// Pulls a player's ball toward the centre each physics step.
    /// </summary>
    /// <param name="other">The collider inside the trigger.</param>
    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player") || HasSomeoneWon) return;

        Vector3 directionToCenter = (transform.position - other.transform.position).normalized;
        other.attachedRigidbody.AddForce(directionToCenter * vortexForce);
    }
}
