using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Patrols a loop of waypoints at a fixed speed.
/// </summary>
public class Enemy : MonoBehaviour
{
    public float speed;
    public List<Transform> waypoints;

    private const float WAYPOINT_RANGE = 1.0f;
    private int waypointIndex;

    /// <summary>
    /// Starts at the first waypoint.
    /// </summary>
    private void Start()
    {
        waypointIndex = 0;
    }

    /// <summary>
    /// Moves one step each frame.
    /// </summary>
    private void Update()
    {
        Move();
    }

    /// <summary>
    /// Walks toward the current waypoint and moves on to the next one when close, looping at the end.
    /// </summary>
    private void Move()
    {
        transform.LookAt(waypoints[waypointIndex]);
        transform.Translate(Vector3.forward * speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, waypoints[waypointIndex].position) < WAYPOINT_RANGE)
        {
            waypointIndex = (waypointIndex + 1) % waypoints.Count;
        }
    }
}
