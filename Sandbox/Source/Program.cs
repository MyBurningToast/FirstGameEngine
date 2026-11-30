using Engine;

using var app = new Sandbox();
app.Run();

public class Sandbox : Application
{
    const bool VSYNC = false;
    public Sandbox() : base(VSYNC, new("App", 720, 500))
    {
        PushLayer(new Game());
    }
}
