using Brutal.GlfwApi;
using Brutal.Numerics;

namespace ToastEngine;

public static class Input
{
    private static GlfwWindow Native => Application.Instance.Window.Native;

    public static bool IsKeyPressed(KeyCode key)
    {
        var state = Native.GetKey((GlfwKey)key);
        return state == GlfwKeyAction.Press || state == GlfwKeyAction.Repeat;
    }

    public static bool IsMouseButtonPressed(MouseCode button)
    {
        return Native.GetMouseButton((GlfwMouseButton)button) == GlfwButtonAction.Press;
    }

    public static float2 GetMousePosition()
    {
        var pos = Native.CursorPos;
        return new float2((float)pos.X, (float)pos.Y);
    }

    public static float GetMouseX() => GetMousePosition().X;
    public static float GetMouseY() => GetMousePosition().Y;
}
