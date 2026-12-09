using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Severity levels supported by GameLogger for filtering, console output and disk persistence.
/// </summary>
public enum LogLevel
{
    Info = 0,
    Warning = 1,
    Error = 2
}

/// <summary>
/// Immutable snapshot of a single log event, including UTC timestamp, severity, catregory, message and stack trace.
/// </summary>
public readonly struct LogEntry
{
    public readonly DateTime TimestampUtc;
    public readonly LogLevel Level;
    public readonly string Category;
    public readonly string Message;
    public readonly string StackTrace;

    /// <summary>
    /// Iitializes a new log entry record.
    /// </summary>
    public LogEntry(DateTime timestampUtc, LogLevel level, string category, string message, string stackTrace)
    {
        TimestampUtc = timestampUtc;
        Level = level;
        Category = category;
        Message = message;
        StackTrace = stackTrace;
    }

    /// <summary>
    /// Formats the log entry into a readable line with local time, appending stack traces and non info entries.
    /// </summary>
    public string FormatLine()
    {
        string timeStr = TimestampUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss.fff");

        // Omit stack traces for Info entries and when no stack trace is present to keep logs concise.
        if (string.IsNullOrEmpty(StackTrace) || Level == LogLevel.Info)
        {
            return $"[{timeStr}] [{Level}] [{Category}] {Message}";
        }

        return $"[{timeStr}] [{Level}] [{Category}] {Message}{Environment.NewLine}{StackTrace}";
    }
}

/// <summary>
/// Thread safe logging utility that buffers recent entries in memory, hooks Unity log callbacks
/// and persists warnings and errors to a session log file on disk.
/// </summary>
public static class GameLogger
{
    private const int DefaultBufferCapacity = 250;

    // Guards shared static state across main thread and callback / background callers.
    private static readonly object SyncLock = new object();

    // Bound ring buffer (via queue eviction) holding the most recent log entries)
    private static readonly Queue<LogEntry> RecentEntries = new Queue<LogEntry>(DefaultBufferCapacity);

    private static bool _initialized;
    private static int _maxBufferSize = DefaultBufferCapacity;
    private static string _logFilePath;

    /// <summary>
    /// Raised whenever a new LogEntry is recorded into the buffer.
    /// </summary>
    public static event Action<LogEntry> OnLogRecorded;

    /// <summary>
    /// Full path to the active session log file on disk, or null before initialization.
    /// </summary>
    public static string LogFilePath => _logFilePath;

    /// <summary>
    /// Configures buffer capacity, creates the session log file path and subscribes to Unity log/quit events.
    /// </summary>
    /// <param name="maxBufferSize">Maximum number of recent entries retained in memory (minimum 32)</param>
    public static void Initialize(int maxBufferSize = DefaultBufferCapacity)
    {
        lock (SyncLock)
        {
            // Enforce a minimum buffer size of 32 so diagnostic history remains usable.
            _maxBufferSize = Math.Max(32, maxBufferSize);

            if (string.IsNullOrEmpty(_logFilePath))
            {
                string logsDir = Path.Combine(Application.persistentDataPath, "Logs");
                Directory.CreateDirectory(logsDir);
                string fileName = $"session_{DateTime.Now:yyyyMMdd_HHmmss}.log";
                _logFilePath = Path.Combine(logsDir, fileName);
            }

            // Guard against duplicate event subscriptions if Initialize is called multiple times.
            if (!_initialized)
            {
                Application.logMessageReceived += HandleUnityLogMessage;
                Application.quitting += Shutdown;
                _initialized = true;
            }
        }
    }

    /// <summary>
    /// Unsubscribes from Unity log and application quit events and marks the logger uninitialized.
    /// </summary>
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

    /// <summary>
    /// Records an informational log entry in memory without echoing to the Unity Console.
    /// </summary>
    /// <param name="category">Logical system or feature category</param>
    /// <param name="message">Log message text</param>
    public static void Info(string category, string message)
    {
        Write(LogLevel.Info, category, message, string.Empty, emitToUnityConsole: false);
    }

    /// <summary>
    /// Records a warning entry with a stack trace, writes it to disk and logs a warning to Unity Console.
    /// </summary>
    /// <param name="category">Logical system or feature category</param>
    /// <param name="message">Warning message text</param>
    public static void Warn(string category, string message)
    {
        Write(LogLevel.Warning, category, message, Environment.StackTrace, emitToUnityConsole: true);
    }

    /// <summary>
    /// Records an error entry with optional exception details and stack trace, writes it to disk
    /// and logs an error to the Unity Console.
    /// </summary>
    /// <param name="category">Logical system or feature category</param>
    /// <param name="message">Error message text</param>
    /// <param name="ex">Optional exception providing type, message and stack trace details</param>
    public static void Error(string category, string message, Exception ex = null)
    {
        string stack = ex != null ? ex.ToString() : Environment.StackTrace;
        string fullMessage = ex != null ? $"{message} | {ex.GetType().Name}: {ex.Message}" : message;
        Write(LogLevel.Error, category, fullMessage, stack, emitToUnityConsole: true);
    }

    /// <summary>
    /// Returns a thread safe array copy of all buffered recent log entries.
    /// </summary>
    public static LogEntry[] GetRecentEntriesSnapshot()
    {
        lock (SyncLock)
        {
            return RecentEntries.ToArray();
        }
    }

    /// <summary>
    /// Converts Unity console log callbacks into buffered entries and presists warnings and errors.
    /// </summary>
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

        // Skip Info callbacks here to avoid duplicating stardard Unity info output.
        if (level == LogLevel.Info)
        {
            return;
        }

        RecordEntry(level, "Unity", condition, stackTrace, writeToDisk: true);
    }

    /// <summary>
    /// Normalizes inputs, records a log entry and optionally forwards warning / errors to Debug.Log.
    /// </summary>
    private static void Write(LogLevel level, string category, string message, string stackTrace, bool emitToUnityConsole)
    {
        if (!_initialized)
        {
            Initialize();
        }

        string safeCategory = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim();

        // Persist warnings and errors to the session log file while keeping Infor entries in memory only.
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

    /// <summary>
    /// Appends a LogEntry to the bounded ring buffer, writes to disk if enabled and notifies subscribers.
    /// </summary>
    private static LogEntry RecordEntry(LogLevel level, string category, string message, string stackTrace, bool writeToDisk)
    {
        LogEntry entry;
        lock (SyncLock)
        {
            entry = new LogEntry(DateTime.UtcNow, level, category, message, stackTrace);

            // Evict oldest entries once capacity is reached so memory usage stays bounded.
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

        // Invoke outside the lock so subscriber callbacks cannot cause reentrant lock contention.
        OnLogRecorded?.Invoke(entry);
        return entry;
    }
}