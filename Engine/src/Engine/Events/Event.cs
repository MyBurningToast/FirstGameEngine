namespace Engine.Events;

// events are blocking for now, they get dispatched and handled immediately
public enum EventType
{
    None = 0,
    WindowClose, WindowResize, WindowFocus, WindowLostFocus, WindowMoved,
    AppTick, AppUpdate, AppRender,
    KeyPressed, KeyReleased, KeyTyped,
    MouseButtonPressed, MouseButtonReleased, MouseMoved, MouseScrolled
}

[Flags]
public enum EventCategory
{
    None = 0,
    Application = 1 << 0,
    Input = 1 << 1,
    Keyboard = 1 << 2,
    Mouse = 1 << 3,
    MouseButton = 1 << 4
}

public delegate void EventCallbackFn(Event e);

public abstract class Event
{
    public abstract EventType Type { get; }
    public abstract EventCategory Category { get; }
    public bool Handled { get; set; }

    public string Name => Type.ToString();

    public bool IsInCategory(EventCategory category) => Category.HasFlag(category);

    public override string ToString() => Name;
}

public readonly struct EventDispatcher(Event e)
{
    public bool Dispatch<T>(Func<T, bool> func) where T : Event
    {
        if (e is not T typed) return false;

        e.Handled = func(typed);
        return true;
    }
}