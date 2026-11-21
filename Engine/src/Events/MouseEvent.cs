using Engine;

namespace Hazel.Events;

public class MouseMovedEvent(float x, float y) : Event
{
    public float X { get; } = x;
    public float Y { get; } = y;

    public override EventType Type => EventType.MouseMoved;
    public override EventCategory Category => EventCategory.Mouse | EventCategory.Input;

    public override string ToString() => $"MouseMovedEvent: {X}, {Y}";
}

public class MouseScrolledEvent(float xOffset, float yOffset) : Event
{
    public float XOffset { get; } = xOffset;
    public float YOffset { get; } = yOffset;

    public override EventType Type => EventType.MouseScrolled;
    public override EventCategory Category => EventCategory.Mouse | EventCategory.Input;

    public override string ToString() => $"MouseScrolledEvent: {XOffset}, {YOffset}";
}

public abstract class MouseButtonEvent(int button) : Event
{
    public int Button { get; } = button;

    public override EventCategory Category => EventCategory.Mouse | EventCategory.Input;
}

public class MouseButtonPressedEvent(int button) : MouseButtonEvent(button)
{
    public override EventType Type => EventType.MouseButtonPressed;

    public override string ToString() => $"MouseButtonPressedEvent: {Button}";
}

public class MouseButtonReleasedEvent(int button) : MouseButtonEvent(button)
{
    public override EventType Type => EventType.MouseButtonReleased;

    public override string ToString() => $"MouseButtonReleasedEvent: {Button}";
}
