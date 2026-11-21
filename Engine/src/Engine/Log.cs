using System.Runtime.CompilerServices;
using Brutal.Logging;
using Microsoft.Extensions.Logging;

namespace Engine;

public sealed class Logger
{
    readonly LogCategory category;

    internal Logger(LogCategory category) => this.category = category;

    // caller info is forwarded so logs go to call site and not this file
    public void Trace(string msg, [CallerMemberName] string member = "", [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) => category.Trace(msg, member, file, line);
    public void Info(string msg, [CallerMemberName] string member = "", [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) => category.Info(msg, member, file, line);
    public void Warn(string msg, [CallerMemberName] string member = "", [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) => category.Warning(msg, member, file, line);
    public void Error(string msg, [CallerMemberName] string member = "", [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) => category.Error(msg, member, file, line);
}

public static class Log
{
    internal static readonly Logger Core = new(LogCategory.Make("ENGINE"));
    public static readonly Logger Client = new(LogCategory.Make("APP"));

    internal static void Init()
    {
        LogSystem.Initialize(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Trace);
            builder.AddConsole();
        });
    }
}
