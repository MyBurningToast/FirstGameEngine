using Engine;
//using static Engine.Log;

public class Sandbox : Application
{
    public override void Run()
    {
        base.Run();
        Log.Client.Trace("Hello world");
        Log.Client.Warn("Hello world");
        Log.Client.Error("Hello world");
    }
}
