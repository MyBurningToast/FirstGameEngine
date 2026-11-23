using Brutal.GlfwApi;
using Engine.Events;

namespace Engine;

public class Application : IDisposable
{
    private readonly Window window;
    private bool running = true;

    public Application()
    {
        Log.Init(showSource:true);

        if (!Glfw.Init())
        {
            var code = Glfw.GetError(out var message);
            throw new InvalidOperationException($"Could not initialize GLFW: {code}, {message}");
        }
        Glfw.ErrorCallback += (code, description) => Log.Core.Error($"GLFW Error ({code}): {description}");

        window = new Window(OnEvent);
    }

    public virtual void Dispose()
    {
        window.Dispose();
        Glfw.Terminate();
    }

    private void OnEvent(Event e)
    {
        new EventDispatcher(e).Dispatch<WindowCloseEvent>(OnWindowClose);
        Log.Core.Trace(e.ToString());
    }

    private bool OnWindowClose(WindowCloseEvent e)
    {
        running = false;
        return true;
    }

    public virtual void Run()
    {
        while (running)
            window.OnUpdate();
    }
}