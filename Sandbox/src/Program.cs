using Engine;
using Engine.Events;

using var app = new Sandbox();
app.Run();

public class Sandbox : Application
{
    public Sandbox()
    {
        PushLayer(new ExampleLayer());
    }
    public override void Run()
    {
        base.Run();
    }
}

public class ExampleLayer : Layer
{
    public ExampleLayer() : base("Example") { }
    //public override void OnUpdate() => Log.Client.Info("layer updated");
    //public override void OnEvent(Event e) => Log.Client.Trace(e.ToString());
}
