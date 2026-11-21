namespace Engine;
public class Application : IDisposable
{
    public virtual void Run()
    {
        var e = new WindowResizeEvent(1280, 720);
        if (e.IsInCategory(EventCategory.Application)) Log.Client.Trace(e.ToString());
        if (e.IsInCategory(EventCategory.Input)) Log.Client.Trace(e.ToString());

        //while (true) { }
    }

    public virtual void Dispose() { }
}