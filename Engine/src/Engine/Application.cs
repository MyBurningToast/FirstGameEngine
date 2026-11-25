using Brutal.GlfwApi;
using Brutal.VulkanApi;
using Engine.Events;
using Engine.Renderer;

namespace Engine;

public class Application : IDisposable
{
    public static Application Instance { get; private set; } = null!;

    public Window Window => _window;
    public VulkanContext Renderer { get; }

    private readonly Window _window;
    private bool _running = true;

    private readonly LayerStack _layerStack = new();
    public void PushLayer(Layer layer) => _layerStack.PushLayer(layer);
    public void PushOverlay(Layer layer) => _layerStack.PushOverlay(layer);

    public Application()
    {
        Instance = this;
        Log.Init(showSource: false);

        // Must be set before Init so init failures get logged
        Glfw.ErrorCallback += (code, description) => Log.Core.Error($"GLFW Error ({code}): {description}");
        if (!Glfw.Init())
        {
            var code = Glfw.GetError(out var message);
            throw new InvalidOperationException($"Could not initialize GLFW: {code}, {message}");
        }
        Log.Core.Info("GLFW initialised");

        // GLFW cant find BRUTALS vulkan loader by itself. touching it first loads it
        _ = Vulkan.GetInstanceProcAddr;

        _window = new Window(OnEvent);
        Renderer = new VulkanContext(_window.Native);

        // Added first so its always the last overlay that draws on top of everything
        PushOverlay(new ImGuiLayer());
    }

    public virtual void Dispose()
    {
        _layerStack.Clear();
        Renderer.Dispose();
        _window.Dispose();
        Glfw.Terminate();

        GC.SuppressFinalize(this);
    }

    private void OnEvent(Event e)
    {
        new EventDispatcher(e).Dispatch<WindowCloseEvent>(OnWindowClose);
        //Log.Core.Trace(e.ToString());

        var layers = _layerStack.Layers;
        for (var i = layers.Count - 1; i >= 0; i--)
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
            _window.OnUpdate(); // poll events

            if (!Renderer.BeginFrame()) // skip frame if swapchain being rebuilt
                continue;

            foreach (var layer in _layerStack.Layers)
                layer.OnUpdate();

            Renderer.EndFrame();
        }      
    }
}
