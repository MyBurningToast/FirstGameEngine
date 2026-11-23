using Brutal.GlfwApi;
using Engine.Events;

namespace Engine;

public class Application : IDisposable
{
    private readonly Window _window;
    private bool _running = true;

    public Application()
    {
        Log.Init(showSource:true);

        if (!Glfw.Init())
        {
            var code = Glfw.GetError(out var message);
            throw new InvalidOperationException($"Could not initialize GLFW: {code}, {message}");
        }
        Glfw.ErrorCallback += (code, description) => Log.Core.Error($"GLFW Error ({code}): {description}");

        _window = new Window(OnEvent);
    }

    public virtual void Dispose()
    {
        _window.Dispose();
        Glfw.Terminate();
    }

    private void OnEvent(Event e)
    {
        new EventDispatcher(e).Dispatch<WindowCloseEvent>(OnWindowClose);
        Log.Core.Trace(e.ToString());
    }

    private bool OnWindowClose(WindowCloseEvent e)
    {
        _running = false;
        return true;
    }

    public virtual void Run()
    {
        while (_running)
            _window.OnUpdate();
    }
}