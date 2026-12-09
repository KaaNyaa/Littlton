using UnityEngine;

/// <summary>
/// Spawns a configured number of tree prefabs at random positions within a rectangular
/// area centered on this GameObject when the scene starts.
/// </summary>
public class ResourceSpawner : MonoBehaviour
{
    public GameObject treePrefab;
    public int numberOfTrees = 10;
    public Vector2 spawnAreaSize = new Vector2(10, 10);

    /// <summary>
    /// Instantiates tree prefabs at random offsets inside spawnAreaSize before the first frame update.
    /// </summary>
    void Start()
    {
        for (int i = 0; i < numberOfTrees; i++)
        {
            Vector2 randomPos = new Vector2(
                Random.Range(-spawnAreaSize.x / 2, spawnAreaSize.x / 2),
                Random.Range(-spawnAreaSize.y / 2, spawnAreaSize.y / 2)
            );

            Instantiate(treePrefab, (Vector2)transform.position + randomPos, Quaternion.identity);
        }
    }

}
