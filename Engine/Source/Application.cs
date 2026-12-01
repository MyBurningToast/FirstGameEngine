using Brutal.GlfwApi;
using Brutal.VulkanApi;
using System.Diagnostics;

namespace ToastEngine;

public class Application : IDisposable
{
    public static Application Instance { get; private set; } = null!;
    private readonly Stopwatch _startup = Stopwatch.StartNew();

    public Window Window => _window;
    public VulkanContext Renderer { get; }
    public Network Network { get; } = new();

    private readonly Window _window;
    private bool _running = true;
    private readonly SplashScreen _splash;

    private readonly LayerStack _layerStack = new();
    internal IReadOnlyList<Layer> Layers => _layerStack.Layers;
    public void PushLayer(Layer layer) => _layerStack.PushLayer(layer);
    public void PushOverlay(Layer layer) => _layerStack.PushOverlay(layer);

    public Application(bool enableVsync, WindowProps? props = null, SplashProps? splash = null)
    {
        Instance = this;
        _splash = new SplashScreen(splash);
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

        _window = new Window(OnEvent, props);
        Renderer = new VulkanContext(_window.Native, enableVsync);
        Renderer2D.Init();

        // Added first so its always the last overlay that draws on top of everything
        PushOverlay(new ImGuiLayer());
    }

    private void OnEvent(Event e)
    {
        new EventDispatcher(e).Dispatch<WindowCloseEvent>(OnWindowClose);
        //Log.Core.Trace(e.ToString());

        // The game doesn't get input until the splash is done
        if (_splash.IsActive && e.IsInCategory(EventCategory.Input))
            return;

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
        _splash.Begin();
        var lastFrame = Stopwatch.GetTimestamp();
        while (_running)
        {
            _window.OnUpdate(); // poll events

            var now = Stopwatch.GetTimestamp();
            var deltaTime = new Timestep((float)Stopwatch.GetElapsedTime(lastFrame, now).TotalSeconds);
            lastFrame = now;

            Network.Poll();

            if (!Renderer.BeginFrame())
                continue;

            if (_splash.IsActive)
            {
                // no layer runs and Time doesnt advance until the logo has been shown
                _splash.OnUpdate(deltaTime);
            }
            else
            {
                Time.Update(deltaTime);
                foreach (var layer in _layerStack.Layers)
                    layer.OnUpdate(deltaTime);
            }

            Renderer.EndFrame();
        }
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
        Network.Dispose();
        Renderer2D.Shutdown();
        Texture2D.DestroyAll();
        Texture2D.ReleaseSharedResources();
        Renderer.Dispose();
        _window.Dispose();
        Glfw.Terminate();

        Log.Core.Info($"Shutdown took {sw.ElapsedMilliseconds} ms");
        GC.SuppressFinalize(this);
    }
}