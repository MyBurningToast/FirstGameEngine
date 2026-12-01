using ToastEngine;

using var app = new Sandbox();
app.Run();

public class Sandbox : Application
{
    const bool VSYNC = false;

    public Sandbox() : base(VSYNC, new("Sandbox", 1280, 720))
    {
        PushLayer(new TestRunner(new QuadsTest(), new TexturesTest(), new CameraTest(), new InputTest()));
    }
}
