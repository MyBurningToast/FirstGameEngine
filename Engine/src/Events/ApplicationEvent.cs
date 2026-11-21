namespace Engine;

public class WindowResizeEvent(uint width, uint height) : Event
{
    public uint Width { get; } = width;
    public uint Height { get; } = height;

    public override EventType Type => EventType.WindowResize;
    public override EventCategory Category => EventCategory.Application;

    public override string ToString() => $"WindowResizeEvent: {Width}, {Height}";
}

public class WindowCloseEvent : Event
{
    public override EventType Type => EventType.WindowClose;
    public override EventCategory Category => EventCategory.Application;
}

// These 3 should prob not be events because its used almost always

public class AppTickEvent : Event
{
    public override EventType Type => EventType.AppTick;
    public override EventCategory Category => EventCategory.Application;
}

public class AppUpdateEvent : Event
{
    public override EventType Type => EventType.AppUpdate;
    public override EventCategory Category => EventCategory.Application;
}

public class AppRenderEvent : Event
{
    public override EventType Type => EventType.AppRender;
    public override EventCategory Category => EventCategory.Application;
}