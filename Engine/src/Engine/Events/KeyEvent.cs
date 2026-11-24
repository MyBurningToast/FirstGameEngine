namespace Engine.Events;

public abstract class KeyEvent(int keyCode) : Event
{
    public int KeyCode { get; } = keyCode;

    public override EventCategory Category => EventCategory.Keyboard | EventCategory.Input;
}

public class KeyPressedEvent(int keyCode, int repeatCount) : KeyEvent(keyCode)
{
    public int RepeatCount { get; } = repeatCount;

    public override EventType Type => EventType.KeyPressed;

    public override string ToString() => $"KeyPressedEvent: {KeyCode} ({RepeatCount} repeats)";
}

public class KeyReleasedEvent(int keyCode) : KeyEvent(keyCode)
{
    public override EventType Type => EventType.KeyReleased;

    public override string ToString() => $"KeyReleasedEvent: {KeyCode}";
}
public class KeyTypedEvent(int keyCode) : KeyEvent(keyCode)
{
    public override EventType Type => EventType.KeyTyped;

    public override string ToString() => $"KeyTypedEvent: {KeyCode}";
}
