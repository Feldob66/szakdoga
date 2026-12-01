using UnityEngine;

/// <summary>
/// Mirror bounce that adds 50% speed.
/// </summary>
public class SuperBounceStrategy : IBounceStrategy
{
    /// <inheritdoc />
    public Vector3 CalculateBounce(Vector3 incomingVelocity, Vector3 normal)
    {
        return Vector3.Reflect(incomingVelocity, normal) * 1.5f;
    }
}
