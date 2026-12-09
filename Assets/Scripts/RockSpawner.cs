using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Procedurally spawns and refreshes rock prefabs inside a configured 2D area while
/// avoiding overlapping colliders on a specified blocking layer.
/// </summary>
public class RockSpawner : MonoBehaviour
{
    [Header("Rock Prefabs")]
    public List<GameObject> rockPrefabs;

    [Header("Spawn Settings")]
    public int totalRocks = 25;
    public Vector2 areaSize = new Vector2(20, 30);
    public LayerMask blockingLayer;

    /// <summary>
    /// Performs an initial rock spawn when the object starts (entry/day transitions can call RespawnRocks directly).
    /// </summary>
    void Start()
    {
        RespawnRocks();
    }

    /// <summary>
    /// Clears existing child rocks and attempts to spawn up to totalRocks non-overlapping prefabs
	/// within areaSize.
    /// </summary>
    public void RespawnRocks()
    {
        // Clean up left over rocks from yesterday
        foreach (Transform child in transform) { Destroy(child.gameObject); }

        for (int i = 0; i < totalRocks; i++)
        {
            Vector2 randomPos = new Vector2(
                Random.Range(-areaSize.x / 2, areaSize.x / 2),
                Random.Range(-areaSize.y / 2, areaSize.y / 2)
            );

            Vector3 spawnPoint = transform.position + (Vector3)randomPos;

            // 0.8f radius to keep the clearing from looking too cluttered
            if (!Physics2D.OverlapCircle(spawnPoint, 0.8f, blockingLayer))
            {
                if (rockPrefabs.Count > 0)
                {
                    GameObject randomRock = rockPrefabs[Random.Range(0, rockPrefabs.Count)];
                    Instantiate(randomRock, spawnPoint, Quaternion.identity, this.transform);
                }
            }
        }
    }

    /// <summary>
    /// Draws a green wireframe rectangle in the Scene view showing the active spawn bounds.
    /// </summary>
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position, new Vector3(areaSize.x, areaSize.y, 0));
    }
}