using UnityEngine;
using System.Collections;

/// <summary>
/// Clears the database respawn flag at the end frame after world resources
/// have had a chance to spawn for the new day
/// </summary>
public class DayInit : MonoBehaviour
{
    /// <summary>
    /// Schedules clearing the respawn flag when DatabaseManager indicates a respawn cycle occurred.
    /// </summary>
    void Start()
    {
        if (DatabaseManager.Instance.needsRespawn)
        {
            StartCoroutine(ClearRespawnFlag());
        }
    }

    /// <summary>
    /// Waits until the end of the current frame so world spawners can read needsRespawn flag,
    /// then resets the flag to false
    /// </summary>
    IEnumerator ClearRespawnFlag()
    {
        // Wait until the very end of the frame so other Start / awake spawners observe needsRespawn == true.
        yield return new WaitForEndOfFrame();

        DatabaseManager.Instance.needsRespawn = false;
        Debug.Log("All resources spawned. Resetting respawn flag for the day.");
    }
}