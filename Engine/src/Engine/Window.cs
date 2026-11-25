using Brutal.GlfwApi;
using Brutal.Numerics;
using Engine;
using Engine.Events;

namespace Engine;

public record WindowProps(string Title = "App", int Width = 1280, int Height = 720);

public sealed class Window : IDisposable
{
    public GlfwWindow Native { get; }

    private readonly EventCallbackFn _eventCallback;

    public int Width => Native.Width;
    public int Height => Native.Height;

    public Window(EventCallbackFn eventCallback, WindowProps? props = null)
    {
        _eventCallback = eventCallback;
        props ??= new WindowProps();

        Glfw.WindowHint(GlfwWindowHint.ClientApi, Glfw.Constants.GLFW_NO_API);

        Native = Glfw.CreateWindow(new GlfwWindow.CreateInfo
        {
            Title = props.Title,
            Size = new int2(props.Width, props.Height)
        });

        Log.Core.Info($"Window created: {Native.Title} ({Native.Width}, {Native.Height})");

        Native.OnSize += (_, size) => _eventCallback(new WindowResizeEvent((uint)size.X, (uint)size.Y));
        Native.OnClose += _ => _eventCallback(new WindowCloseEvent());

        Native.OnKey += (_, key, _, action, _) => _eventCallback(action switch
        {
            GlfwKeyAction.Press => new KeyPressedEvent((int)key, 0),
            GlfwKeyAction.Release => new KeyReleasedEvent((int)key),
            GlfwKeyAction.Repeat => new KeyPressedEvent((int)key, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        });

        Native.OnChar += (_, codepoint) => _eventCallback(new KeyTypedEvent((int)codepoint));

        Native.OnMouseButton += (_, button, action, _) => _eventCallback(action switch
        {
            GlfwButtonAction.Press => new MouseButtonPressedEvent((int)button),
            GlfwButtonAction.Release => new MouseButtonReleasedEvent((int)button),
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        });

        Native.OnScroll += (_, offset) => _eventCallback(new MouseScrolledEvent((float)offset.X, (float)offset.Y));
        Native.OnCursorPos += (_, pos) => _eventCallback(new MouseMovedEvent((float)pos.X, (float)pos.Y));
    }

    public void OnUpdate() => Glfw.PollEvents();

    public void Dispose()
    {
        Native.Dispose();
        Log.Core.Info("Window destroyed");
    }
}
