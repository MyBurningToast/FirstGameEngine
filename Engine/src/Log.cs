using Brutal.Logging;

namespace Engine;
public static class Log
{
    public static readonly LogCategory Core = LogCategory.Make("ENGINE");
    public static readonly LogCategory Client = LogCategory.Make("APP");
}
