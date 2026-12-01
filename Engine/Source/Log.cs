using System.Runtime.CompilerServices;

namespace ToastEngine;

public enum LogLevel
{
    Trace = 0,
    Debug = 1,
    Info = 2,
    Warn = 3,
    Error = 4,
    None = 5
}

public sealed class Logger
{
    private readonly string _category;

    internal Logger(string category) => _category = category;

    public void Trace(
        string msg,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => Log.Write(LogLevel.Trace, _category, msg, member, file, line);

    public void Debug(
        string msg,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => Log.Write(LogLevel.Debug, _category, msg, member, file, line);

    public void Info(
        string msg,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => Log.Write(LogLevel.Info, _category, msg, member, file, line);

    public void Warn(
        string msg,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => Log.Write(LogLevel.Warn, _category, msg, member, file, line);

    public void Error(
        string msg,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => Log.Write(LogLevel.Error, _category, msg, member, file, line);
}

public static class Log
{
    private static readonly Lock _lock = new();
    private static LogLevel _minLevel;
    private static bool _showSource;

    internal static readonly Logger Core = new("ENGINE");
    public static readonly Logger Client = new("APP");

    internal static void Init(LogLevel minLevel = LogLevel.Trace, bool showSource = true)
    {
        _minLevel = minLevel;
        _showSource = showSource;
    }

    internal static void Write(LogLevel level, string category, string msg, string member, string file, int line)
    {
        // None is only a min level, not a message level
        if (level == LogLevel.None) throw new ArgumentOutOfRangeException(nameof(level));
        if (level < _minLevel) return;

        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        var fileName = Path.GetFileName(file);
        var levelTag = level switch
        {
            LogLevel.Trace => "TRC",
            LogLevel.Debug => "DBG",
            LogLevel.Info => "INF",
            LogLevel.Warn => "WRN",
            LogLevel.Error => "ERR",
            _ => throw new ArgumentOutOfRangeException(nameof(level))
        };

        lock (_lock)
        {
            var prevColor = Console.ForegroundColor;
            Console.ForegroundColor = level switch
            {
                LogLevel.Trace => ConsoleColor.DarkGray,
                LogLevel.Debug => ConsoleColor.Cyan,
                LogLevel.Info => ConsoleColor.Gray,
                LogLevel.Warn => ConsoleColor.Yellow,
                LogLevel.Error => ConsoleColor.Red,
                _ => throw new ArgumentOutOfRangeException(nameof(level))
            };

            var source = _showSource ? $" ({fileName}:{line} -> {member})" : "";
            Console.WriteLine($"[{timestamp}] [{levelTag}] [{category}] {msg}{source}");
            Console.ForegroundColor = prevColor;
        }
    }
}
