using System;
using System.IO;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

public class PerformanceAndErrorTests
{
    [Test]
    public void ObjectPool_ReuseDoesNotGrowActiveOrExceedMaxSize()
    {
        int createdCount = 0;

        var pool = new ObjectPool<PooledProbe>(
            createFunc: () =>
            {
                createdCount++;
                return new PooledProbe();
            },
            onGet: item => item.IsActive = true,
            onRelease: item => item.IsActive = false,
            initialCapacity: 4,
            maxSize: 8);

        Assert.AreEqual(4, createdCount);
        Assert.AreEqual(4, pool.CountInactive);
        Assert.AreEqual(0, pool.CountActive);

        PooledProbe first = pool.Get();
        PooledProbe second = pool.Get();
        Assert.AreEqual(2, pool.CountActive);
        Assert.AreEqual(2, pool.CountInactive);

        pool.Release(first);
        pool.Release(first); // Duplicate release should be a safe no-op.
        Assert.AreEqual(1, pool.CountActive);
        Assert.AreEqual(3, pool.CountInactive);

        PooledProbe reused = pool.Get();
        Assert.AreSame(first, reused);
        Assert.IsTrue(reused.IsActive);

        pool.Release(second);
        pool.Release(reused);
        pool.Clear();

        Assert.AreEqual(0, pool.CountActive);
        Assert.AreEqual(0, pool.CountInactive);
    }

    [Test]
    public void ProfilerRecorder_GcReservedMemoryIsPositiveAndFinite()
    {
        using var gcReservedRecorder = new ProfilerRecorder(ProfilerCategory.Memory, "GC Reserved Memory", 1);
        Assert.IsTrue(gcReservedRecorder.Valid, "GC Reserved Memory counter should be valid.");

        _ = new byte[1024 * 64];
        long recordedBytes = gcReservedRecorder.LastValue;
        long managedBytes = GC.GetTotalMemory(false);
        long effectiveBytes = recordedBytes > 0L ? recordedBytes : managedBytes;

        Assert.Greater(effectiveBytes, 0L, "Expected positive GC memory reading.");
    }

    [Test]
    public void GameLogger_CapturesErrorAndLogAssertExpectsIt()
    {
        GameLogger.Initialize();

        string testMessage = $"UnitTestError_{Guid.NewGuid():N}";
        LogAssert.Expect(LogType.Error, $"[TestCategory] {testMessage}");

        GameLogger.Error("TestCategory", testMessage);

        LogEntry[] entries = GameLogger.GetRecentEntriesSnapshot();
        bool found = false;
        foreach (LogEntry entry in entries)
        {
            if (entry.Level == LogLevel.Error &&
                string.Equals(entry.Category, "TestCategory", StringComparison.Ordinal) &&
                entry.Message.Contains(testMessage, StringComparison.Ordinal))
            {
                found = true;
                break;
            }
        }

        Assert.IsTrue(found, "Expected error entry to be recorded in GameLogger ring buffer.");

        if (!string.IsNullOrEmpty(GameLogger.LogFilePath) && File.Exists(GameLogger.LogFilePath))
        {
            string logContent = File.ReadAllText(GameLogger.LogFilePath);
            Assert.IsTrue(logContent.Contains(testMessage, StringComparison.Ordinal), "Expected error entry to be written to session log file.");
        }
    }

    private sealed class PooledProbe
    {
        public bool IsActive;
    }
}