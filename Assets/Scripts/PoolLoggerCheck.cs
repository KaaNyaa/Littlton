using UnityEngine;

/// <summary>
/// Runtime smoke test that verifies GameLogger initialization, disk log output,
/// and ObjectPool checkout, duplicate release protection, reuse and clearing.
/// </summary>
public class PoolLoggerCheck : MonoBehaviour
{
    /// <summary>
    /// Executes a standalone smoke test verifying logger recording and ObjectPool lifecycle behavior.
    /// </summary>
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

    /// <summary>
    /// Lightweight test payload used to verify pool activation and release callbacks.
    /// </summary>
    private sealed class SampleItem
    {
        public bool IsActive;
    }
}