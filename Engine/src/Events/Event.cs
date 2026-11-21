namespace Engine;

// events are blocking for now, they get dispatched and handled immediately
public enum EventType
{
    None = 0,
    WindowClose, WindowResize, WindowFocus, WindowLostFocus, WindowMoved,
    AppTick, AppUpdate, AppRender,
    KeyPressed, KeyReleased,
    MouseButtonPressed, MouseButtonReleased, MouseMoved, MouseScrolled
}

[Flags]
public enum EventCategory
{
    None = 0,
    Application     = 1 << 0,
    Input           = 1 << 1,
    Keyboard        = 1 << 2,
    Mouse           = 1 << 3,
    MouseButton     = 1 << 4
}

public abstract class Event
{
    public abstract EventType Type { get; }
    public abstract EventCategory Category { get; }
    public bool Handled { get; internal set; }

    public string Name => Type.ToString();

    public bool IsInCategory(EventCategory category) => (Category & category) != 0;

    public override string ToString() => Name;
}

public readonly struct EventDispatcher(Event e)
{
    // returns true if the event was a T (handler result goes into e.Handled)
    public bool Dispatch<T>(Func<T, bool> func) where T : Event
    {
        if (e is not T typed) return false;

        e.Handled = func(typed);
        return true;
    }
}