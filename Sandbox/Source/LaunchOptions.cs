public enum NetMode { Offline, Host, Join }

/// <summary>
/// no args = offline, <c>--host [port]</c>, <c>--join &lt;address&gt; [port]</c>
/// </summary>
public readonly record struct LaunchOptions(NetMode Mode, string Address, ushort Port)
{
    private const ushort DEFAULT_PORT = 12345;
    private const string USAGE = "Usage: (no args) | --host [port] | --join <address> [port]";

    public static LaunchOptions Parse(string[] args)
    {
        if (args.Length == 0)
            return new(NetMode.Offline, "", DEFAULT_PORT);

        switch (args[0])
        {
            case "--host":
                if (args.Length > 2) throw new ArgumentException(USAGE);
                return new(NetMode.Host, "", args.Length == 2 ? ushort.Parse(args[1]) : DEFAULT_PORT);

            case "--join":
                if (args.Length is < 2 or > 3) throw new ArgumentException(USAGE);
                return new(NetMode.Join, args[1], args.Length == 3 ? ushort.Parse(args[2]) : DEFAULT_PORT);

            default:
                throw new ArgumentException($"Unknown argument '{args[0]}', {USAGE}");
        }
    }
}
