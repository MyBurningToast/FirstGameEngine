using Brutal.ImGuiApi;
using Brutal.Numerics;
using Engine;
using Engine.Events;
using Engine.Renderer;

public class CameraTest : TestScene
{
    public override string Name => "Camera: mouse to world, visible bounds";

    public override string Description => "The yellow square should always stay under the mouse";


    private FreeCamera _camera;
    private float2 _mouseWorld;
    private bool _drawDots = true;

    public override void OnAttach() => _camera = new FreeCamera(5f);

    public override void OnEvent(Event e) => _camera.OnEvent(e);

    public override void OnUpdate(Timestep ts)
    {
        _camera.OnUpdate(ts);

        Renderer2D.BeginScene(_camera.Camera);

        //  keep the lines the same thickness on screen
        var unitsPerPixel = 2f * _camera.ZoomLevel / Application.Instance.Window.Height;

        DrawGridLines(Renderer2D.VisibleAabb, unitsPerPixel);

        if (_drawDots)
        {
            for (var y = -50; y <= 50; y++)
            {
                for (var x = -50; x <= 50; x++)
                    Renderer2D.DrawQuad(new float2(x, y), new float2(0.15f, 0.15f), new float4((x + 50) / 100f, 0.5f, (y + 50) / 100f, 1f));
            }
        }

        // x is red y is green
        const float AXIS_LENGTH = 10000f;
        Renderer2D.DrawQuad(float2.Zero, new float2(AXIS_LENGTH, unitsPerPixel * 2f), new float4(0.9f, 0.2f, 0.2f, 1f));
        Renderer2D.DrawQuad(float2.Zero, new float2(unitsPerPixel * 2f, AXIS_LENGTH), new float4(0.2f, 0.9f, 0.2f, 1f));

        _mouseWorld = _camera.Camera.ScreenToWorld(Input.GetMousePosition());
        Renderer2D.DrawQuad(_mouseWorld, new float2(unitsPerPixel * 12f, unitsPerPixel * 12f), new float4(1f, 0.9f, 0.1f, 1f));

        Renderer2D.EndScene();
    }

    // Keeps around 100 grid lines visible by spacing them out when zoomed out.
    private static void DrawGridLines(Aabb2D bounds, float unitsPerPixel)
    {
        var size = bounds.Max - bounds.Min;
        var center = (bounds.Min + bounds.Max) * 0.5f;
        var step = Math.Max(1, (int)MathF.Ceiling(MathF.Max(size.X, size.Y) / 100f));
        var color = new float4(0.3f, 0.3f, 0.35f, 1f);

        var firstX = (int)MathF.Floor(bounds.Min.X / step) * step;
        for (var x = firstX; x <= bounds.Max.X; x += step)
            Renderer2D.DrawQuad(new float2(x, center.Y), new float2(unitsPerPixel, size.Y), color);

        var firstY = (int)MathF.Floor(bounds.Min.Y / step) * step;
        for (var y = firstY; y <= bounds.Max.Y; y += step)
            Renderer2D.DrawQuad(new float2(center.X, y), new float2(size.X, unitsPerPixel), color);
    }




    public override void OnImGuiRender()
    {
        var mouse = Input.GetMousePosition();
        var bounds = Renderer2D.VisibleAabb;

        ImGui.Begin("Camera"u8);
        ImGui.Text($"Mouse pixel: {mouse.X:F0}, {mouse.Y:F0}");
        ImGui.Text($"Mouse world: {_mouseWorld.X:F2}, {_mouseWorld.Y:F2}");
        ImGui.Separator();
        ImGui.Text($"Camera position: {_camera.Camera.Position.X:F2}, {_camera.Camera.Position.Y:F2}");
        ImGui.Text($"Camera rotation: {_camera.Camera.Rotation:F1} degrees");
        ImGui.Text($"Zoom: {_camera.ZoomLevel:F2}");
        ImGui.Separator();
        ImGui.Text($"Visible min: {bounds.Min.X:F2}, {bounds.Min.Y:F2}");
        ImGui.Text($"Visible max: {bounds.Max.X:F2}, {bounds.Max.Y:F2}");
        ImGui.Checkbox("Draw dots"u8, ref _drawDots);
        ImGui.Text("WASD move, Q E rotate, R reset"u8);
        ImGui.End();
    }
}


