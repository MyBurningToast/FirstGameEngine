using Engine;

var options = LaunchOptions.Parse(args);
using var app = new Sandbox(options);
app.Run();

public class Sandbox : Application
{
    const bool VSYNC = false;
    public Sandbox(LaunchOptions options) : base(VSYNC, new($"App ({options.Mode})", 720, 500))
    {
        PushLayer(new Game(options));
    }
}
