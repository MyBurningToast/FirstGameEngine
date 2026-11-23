using Brutal.GlfwApi;
using Engine.Events;

namespace Engine;

public class Application : IDisposable
{
    private readonly Window _window;
    private bool _running = true;

    private readonly LayerStack _layerStack = new();
    public void PushLayer(Layer layer) => _layerStack.PushLayer(layer);
    public void PushOverlay(Layer layer) => _layerStack.PushOverlay(layer);

    public Application()
    {
        Glfw.ErrorCallback += (code, description) => Log.Core.Error($"GLFW Error ({code}): {description}");
        Log.Init(showSource:true);

        if (!Glfw.Init())
        {
            var code = Glfw.GetError(out var message);
            throw new InvalidOperationException($"Could not initialize GLFW: {code}, {message}");
        }

        _window = new Window(OnEvent);
    }

    public virtual void Dispose()
    {
        _window.Dispose();
        Glfw.Terminate();
        GC.SuppressFinalize(this);
    }

    private void OnEvent(Event e)
    {
        new EventDispatcher(e).Dispatch<WindowCloseEvent>(OnWindowClose);
        Log.Core.Trace(e.ToString());

        var layers = _layerStack.Layers;
        for (int i = layers.Count - 1; i >= 0; i--)
        {
            layers[i].OnEvent(e);
            if (e.Handled) break;
        }
    }

    private bool OnWindowClose(WindowCloseEvent e)
    {
        _running = false;
        return true;
    }

    public virtual void Run()
    {
        while (_running)
        {
            foreach (var layer in _layerStack.Layers)
                layer.OnUpdate();
            _window.OnUpdate();
        }      
    }
}
