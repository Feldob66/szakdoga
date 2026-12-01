using UnityEngine;

/// <summary>
/// Spins the object around its Z axis, used for the windmill and pickups.
/// </summary>
public class Rotator : MonoBehaviour
{
    private const float ROTATION_SPEED = 45f * 1.36f; // degrees per second

    /// <summary>
    /// Rotates by the frame's share of the speed.
    /// </summary>
    private void Update()
    {
        transform.Rotate(new Vector3(0, 0, ROTATION_SPEED) * Time.deltaTime);
    }
}
