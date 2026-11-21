namespace Engine;
public sealed class Logger
{
    private readonly string _name;
    static readonly object Lock = new();

    internal Logger(string name)
    {
        _name = name;
    }

    public void Trace(string msg) => Write(ConsoleColor.Gray, "TRACE", msg);
    public void Info(string msg) => Write(ConsoleColor.Green, "INFO", msg);
    public void Warn(string msg) => Write(ConsoleColor.Yellow, "WARN", msg);
    public void Error(string msg) => Write(ConsoleColor.Red, "ERROR", msg);

    private void Write(ConsoleColor color, string level, string msg)
    {
        lock (Lock)
        {
            Console.ForegroundColor = color;
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {_name} {level}: {msg}");
            Console.ResetColor();
        }
    }
}

public static class Log
{
    internal static readonly Logger Core = new("Engine");
    public static readonly Logger Client = new("App");
}