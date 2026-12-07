using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public enum LogLevel
{
    Info = 0,
    Warning = 1,
    Error = 2
}

public readonly struct LogEntry
{
    public readonly DateTime TimestampUtc;
    public readonly LogLevel Level;
    public readonly string Category;
    public readonly string Message;
    public readonly string StackTrace;

    public LogEntry(DateTime timestampUtc, LogLevel level, string category, string message, string stackTrace)
    {
        TimestampUtc = timestampUtc;
        Level = level;
        Category = category;
        Message = message;
        StackTrace = stackTrace;
    }

    public string FormatLine()
    {
        string timeStr = TimestampUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss.fff");
        if (string.IsNullOrEmpty(StackTrace) || Level == LogLevel.Info)
        {
            return $"[{timeStr}] [{Level}] [{Category}] {Message}";
        }

        return $"[{timeStr}] [{Level}] [{Category}] {Message}{Environment.NewLine}{StackTrace}";
    }
}

public static class GameLogger
{
    private const int DefaultBufferCapacity = 250;
    private static readonly object SyncLock = new object();
    private static readonly Queue<LogEntry> RecentEntries = new Queue<LogEntry>(DefaultBufferCapacity);

    private static bool _initialized;
    private static int _maxBufferSize = DefaultBufferCapacity;
    private static string _logFilePath;

    public static event Action<LogEntry> OnLogRecorded;

    public static string LogFilePath => _logFilePath;

    public static void Initialize(int maxBufferSize = DefaultBufferCapacity)
    {
        lock (SyncLock)
        {
            _maxBufferSize = Math.Max(32, maxBufferSize);

            if (string.IsNullOrEmpty(_logFilePath))
            {
                string logsDir = Path.Combine(Application.persistentDataPath, "Logs");
                Directory.CreateDirectory(logsDir);
                string fileName = $"session_{DateTime.Now:yyyyMMdd_HHmmss}.log";
                _logFilePath = Path.Combine(logsDir, fileName);
            }

            if (!_initialized)
            {
                Application.logMessageReceived += HandleUnityLogMessage;
                Application.quitting += Shutdown;
                _initialized = true;
            }
        }
    }

    public static void Shutdown()
    {
        lock (SyncLock)
        {
            if (!_initialized)
            {
                return;
            }

            Application.logMessageReceived -= HandleUnityLogMessage;
            Application.quitting -= Shutdown;
            _initialized = false;
        }
    }

    public static void Info(string category, string message)
    {
        Write(LogLevel.Info, category, message, string.Empty, emitToUnityConsole: false);
    }

    public static void Warn(string category, string message)
    {
        Write(LogLevel.Warning, category, message, Environment.StackTrace, emitToUnityConsole: true);
    }

    public static void Error(string category, string message, Exception ex = null)
    {
        string stack = ex != null ? ex.ToString() : Environment.StackTrace;
        string fullMessage = ex != null ? $"{message} | {ex.GetType().Name}: {ex.Message}" : message;
        Write(LogLevel.Error, category, fullMessage, stack, emitToUnityConsole: true);
    }

    public static LogEntry[] GetRecentEntriesSnapshot()
    {
        lock (SyncLock)
        {
            return RecentEntries.ToArray();
        }
    }

    private static void HandleUnityLogMessage(string condition, string stackTrace, LogType type)
    {
        LogLevel level = type switch
        {
            LogType.Warning => LogLevel.Warning,
            LogType.Error => LogLevel.Error,
            LogType.Assert => LogLevel.Error,
            LogType.Exception => LogLevel.Error,
            _ => LogLevel.Info
        };

        if (level == LogLevel.Info)
        {
            return;
        }

        RecordEntry(level, "Unity", condition, stackTrace, writeToDisk: true);
    }

    private static void Write(LogLevel level, string category, string message, string stackTrace, bool emitToUnityConsole)
    {
        if (!_initialized)
        {
            Initialize();
        }

        string safeCategory = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim();
        LogEntry entry = RecordEntry(level, safeCategory, message ?? string.Empty, stackTrace ?? string.Empty, writeToDisk: level >= LogLevel.Warning);

        if (!emitToUnityConsole)
        {
            return;
        }

        if (level == LogLevel.Error)
        {
            Debug.LogError($"[{safeCategory}] {entry.Message}");
        }
        else if (level == LogLevel.Warning)
        {
            Debug.LogWarning($"[{safeCategory}] {entry.Message}");
        }
    }

    private static LogEntry RecordEntry(LogLevel level, string category, string message, string stackTrace, bool writeToDisk)
    {
        LogEntry entry;
        lock (SyncLock)
        {
            entry = new LogEntry(DateTime.UtcNow, level, category, message, stackTrace);

            while (RecentEntries.Count >= _maxBufferSize)
            {
                RecentEntries.Dequeue();
            }

            RecentEntries.Enqueue(entry);

            if (writeToDisk && !string.IsNullOrEmpty(_logFilePath))
            {
                try
                {
                    File.AppendAllText(_logFilePath, entry.FormatLine() + Environment.NewLine, Encoding.UTF8);
                }
                catch (IOException)
                {
                    // Avoid throwing inside logger file write if disk is locked.
                }
                catch (UnauthorizedAccessException)
                {
                    // Avoid throwing inside logger file write on restricted paths.
                }
            }
        }

        OnLogRecorded?.Invoke(entry);
        return entry;
    }
}