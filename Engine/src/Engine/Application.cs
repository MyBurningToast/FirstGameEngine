using Brutal.GlfwApi;
using Brutal.VulkanApi;
using Engine.Events;
using Engine.Renderer;
using System.Diagnostics;

namespace Engine;

public class Application : IDisposable
{
    public static Application Instance { get; private set; } = null!;
    private readonly Stopwatch _startup = Stopwatch.StartNew();

    public Window Window => _window;
    public VulkanContext Renderer { get; }

    private readonly Window _window;
    private bool _running = true;

    private float _fpsTimer;
    private int _fpsFrames;
    private const float FPS_UPDATE_INTERVAL_SECONDS = 0.5f;

    /// <summary>Time the last frame took</summary>
    public Timestep FrameTime { get; private set; }

    /// <summary>Averaged over about half a second</summary>
    public float FramesPerSecond { get; private set; }

    private readonly LayerStack _layerStack = new();
    internal IReadOnlyList<Layer> Layers => _layerStack.Layers;
    public void PushLayer(Layer layer) => _layerStack.PushLayer(layer);
    public void PushOverlay(Layer layer) => _layerStack.PushOverlay(layer);

    public Application()
    {
        Instance = this;
        Log.Init(showSource: false);
        Log.Core.Info("Application starting...");

        // Must be set before Init so init failures get logged
        Glfw.ErrorCallback += (code, description) => Log.Core.Error($"GLFW Error ({code}): {description}");
        if (!Glfw.Init())
        {
            var code = Glfw.GetError(out var message);
            throw new InvalidOperationException($"Could not initialize GLFW: {code}, {message}");
        }
        Log.Core.Debug("GLFW initialised");

        // GLFW cant find BRUTALS vulkan loader by itself. touching it first loads it
        _ = Vulkan.GetInstanceProcAddr;

        _window = new Window(OnEvent);
        Renderer = new VulkanContext(_window.Native);
        Renderer2D.Init();

        // Added first so its always the last overlay that draws on top of everything
        PushOverlay(new ImGuiLayer());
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

    public virtual void Run()
    {
        Log.Core.Info($"Startup took {_startup.ElapsedMilliseconds} ms");
        var lastFrame = Stopwatch.GetTimestamp();
        while (_running)
        {
            _window.OnUpdate(); // poll events

            var now = Stopwatch.GetTimestamp();
            var timestep = new Timestep((float)Stopwatch.GetElapsedTime(lastFrame, now).TotalSeconds);
            lastFrame = now;

            FrameTime = timestep;
            UpdateFramesPerSecond(timestep);

            if (!Renderer.BeginFrame())
                continue;

            foreach (var layer in _layerStack.Layers)
                layer.OnUpdate(timestep);

            Renderer.EndFrame();
        }
    }

    private void UpdateFramesPerSecond(Timestep ts)
    {
        _fpsTimer += ts;
        _fpsFrames++;

        if (_fpsTimer < FPS_UPDATE_INTERVAL_SECONDS) return;

        FramesPerSecond = _fpsFrames / _fpsTimer;
        _fpsTimer = 0f;
        _fpsFrames = 0;
    }

    private bool OnWindowClose(WindowCloseEvent e)
    {
        Shutdown();
        return true;
    }

    public void Shutdown()
    {
        Log.Core.Info("Shutdown requested");
        _running = false;
    }

    public virtual void Dispose()
    {
        Log.Core.Info("Shutting down...");
        var sw = Stopwatch.StartNew();

        _layerStack.Clear();
        Renderer2D.Shutdown();
        Texture2D.ReleaseSharedResources();
        Renderer.Dispose();
        _window.Dispose();
        Glfw.Terminate();

        Log.Core.Info($"Shutdown took {sw.ElapsedMilliseconds} ms");
        GC.SuppressFinalize(this);
    }
}