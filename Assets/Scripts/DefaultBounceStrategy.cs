using UnityEngine;

/// <summary>
/// Plain mirror bounce with no speed change.
/// </summary>
public class DefaultBounceStrategy : IBounceStrategy
{
    /// <inheritdoc />
    public Vector3 CalculateBounce(Vector3 incomingVelocity, Vector3 normal)
    {
        return Vector3.Reflect(incomingVelocity, normal);
    }
}
