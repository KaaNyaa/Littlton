using UnityEngine;

public class PoolLoggerCheck : MonoBehaviour
{
    private void Start()
    {
        GameLogger.Initialize();
        GameLogger.Info("SmokeTest", "Starting pool and logger verification.");

        var pool = new ObjectPool<SampleItem>(
            createFunc: () => new SampleItem(),
            onGet: item => item.IsActive = true,
            onRelease: item => item.IsActive = false,
            initialCapacity: 2,
            maxSize: 3);

        SampleItem first = pool.Get();
        SampleItem second = pool.Get();
        pool.Release(first);
        pool.Release(first); // Duplicate release should be ignored safely.

        SampleItem third = pool.Get();
        if (!ReferenceEquals(first, third))
        {
            GameLogger.Error("SmokeTest", "Expected released item to be reused.");
        }
        else
        {
            GameLogger.Info("SmokeTest", $"Pool reuse passed. Active={pool.CountActive}, Inactive={pool.CountInactive}");
        }

        GameLogger.Warn("SmokeTest", "Sample warning written to disk log.");
        Debug.Log($"Log file path: {GameLogger.LogFilePath}");
        pool.Clear();
        second.IsActive = false;
    }

    private sealed class SampleItem
    {
        public bool IsActive;
    }
}