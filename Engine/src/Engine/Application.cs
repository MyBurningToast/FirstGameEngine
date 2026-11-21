using Brutal.GlfwApi;
using Engine.Events;

namespace Engine;

public class Application : IDisposable
{
    readonly Window window;
    bool running = true;

    public Application()
    {
        Log.Init();

        if (!Glfw.Init())
        {
            var code = Glfw.GetError(out var message);
            throw new InvalidOperationException($"Could not initialize GLFW: {code}, {message}");
        }
        Glfw.ErrorCallback += (code, description) => Log.Core.Error($"GLFW Error ({code}): {description}");

        window = new Window
        {
            EventCallback = OnEvent
        };
    }

    public virtual void Dispose()
    {
        window.Dispose();
        Glfw.Terminate();
    }

    void OnEvent(Event e)
    {
        new EventDispatcher(e).Dispatch<WindowCloseEvent>(OnWindowClose);
        Log.Core.Trace(e.ToString());
    }

    bool OnWindowClose(WindowCloseEvent e)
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