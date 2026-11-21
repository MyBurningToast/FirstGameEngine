using Brutal.GlfwApi;
using Brutal.Numerics;
using Engine;
using Engine.Events;

namespace Engine;

public record WindowProps(string Title = "App", int Width = 1280, int Height = 720);

public sealed class Window : IDisposable
{
    public GlfwWindow Native { get; }

    // throws if not set before the first event fires
    public EventCallbackFn EventCallback { get; set; } = null!;

    public int Width => Native.Width;
    public int Height => Native.Height;

    public Window(WindowProps? props = null)
    {
        props ??= new WindowProps();
        Log.Core.Info($"Creating window {props.Title} ({props.Width}, {props.Height})");

        Glfw.WindowHint(GlfwWindowHint.ClientApi, Glfw.Constants.GLFW_NO_API);

        Native = Glfw.CreateWindow(new GlfwWindow.CreateInfo
        {
            Title = props.Title,
            Size = new int2(props.Width, props.Height)
        });

        Native.OnSize += (_, size) => EventCallback(new WindowResizeEvent((uint)size.X, (uint)size.Y));
        Native.OnClose += _ => EventCallback(new WindowCloseEvent());

        Native.OnKey += (_, key, _, action, _) => EventCallback(action switch
        {
            GlfwKeyAction.Press => new KeyPressedEvent((int)key, 0),
            GlfwKeyAction.Release => new KeyReleasedEvent((int)key),
            GlfwKeyAction.Repeat => new KeyPressedEvent((int)key, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        });

        Native.OnMouseButton += (_, button, action, _) => EventCallback(action switch
        {
            GlfwButtonAction.Press => new MouseButtonPressedEvent((int)button),
            GlfwButtonAction.Release => new MouseButtonReleasedEvent((int)button),
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        });

        Native.OnScroll += (_, offset) => EventCallback(new MouseScrolledEvent((float)offset.X, (float)offset.Y));
        Native.OnCursorPos += (_, pos) => EventCallback(new MouseMovedEvent((float)pos.X, (float)pos.Y));
    }

    public void OnUpdate() => Glfw.PollEvents();

    public void Dispose() => Native.Dispose();
}