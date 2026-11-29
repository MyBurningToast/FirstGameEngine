using Brutal.Numerics;
using Engine.Events;
using Engine.Renderer;
using Engine;

public class CameraController
{
    public readonly OrthographicCamera Camera;

    private float _minZoom = 0.25f;
    private float _zoomStep = 0.25f;
    private float _aspectRatio;
    private float _zoomLevel
    {
        get;
        set
        {
            field = MathF.Max(value, _minZoom);
            UpdateProjection();
        }
    } = 5f;

    private float2 _position;
    private float2 _deadzone = new(1f, 1f);

    public CameraController(float aspectRatio)
    {
        _aspectRatio = aspectRatio;
        Camera = new OrthographicCamera(-_aspectRatio * _zoomLevel, _aspectRatio * _zoomLevel, -_zoomLevel, _zoomLevel);
    }

    public void OnUpdate(Timestep ts, float2 playerPos)
    {
        var offset = playerPos - _position;
        if (offset.X > _deadzone.X)
            _position.X += offset.X - _deadzone.X;
        else if (offset.X < -_deadzone.X)
            _position.X += offset.X + _deadzone.X;

        if (offset.Y > _deadzone.Y)
            _position.Y += offset.Y - _deadzone.Y;
        else if (offset.Y < -_deadzone.Y)
            _position.Y += offset.Y + _deadzone.Y;





        Camera.Position = new float3(_position, 0f);
    }

    public void OnEvent(Event e)
    {
        var dispatcher = new EventDispatcher(e);
        dispatcher.Dispatch<MouseScrolledEvent>(OnMouseScrolled);
        dispatcher.Dispatch<WindowResizeEvent>(OnWindowResized);
    }

    private bool OnMouseScrolled(MouseScrolledEvent e)
    {
        _zoomLevel -= e.YOffset * _zoomStep;
        return false;
    }

    private bool OnWindowResized(WindowResizeEvent e)
    {
        _aspectRatio = (float)e.Width / e.Height;
        UpdateProjection();
        return false;
    }

    private void UpdateProjection() =>
        Camera.SetProjection(-_aspectRatio * _zoomLevel, _aspectRatio * _zoomLevel, -_zoomLevel, _zoomLevel);
}