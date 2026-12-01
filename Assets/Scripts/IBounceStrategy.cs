using UnityEngine;

/// <summary>
/// How a ball's velocity changes when it bounces off a surface.
/// </summary>
public interface IBounceStrategy
{
    /// <summary>
    /// Velocity after bouncing.
    /// </summary>
    /// <param name="incomingVelocity">Velocity before the hit.</param>
    /// <param name="normal">Surface normal at the hit.</param>
    /// <returns>The new velocity.</returns>
    Vector3 CalculateBounce(Vector3 incomingVelocity, Vector3 normal);
}
