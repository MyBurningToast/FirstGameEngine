using Brutal.Numerics;
using Engine.Events;
using Engine.Renderer;
using Engine;

public class CameraController
{
    public readonly OrthographicCamera Camera;

    private float _minZoom = 0.25f;
    private float _zoomStep = 0.25f;
    private float _rotationSpeed = 180f;
    private float _translationSpeed = 5f;
    private float _aspectRatio;
    private float2 _position;
    private float _rotation;
    private float _zoomLevel
    {
        get;
        set
        {
            field = MathF.Max(value, _minZoom);
            UpdateProjection();
        }
    } = 5f;

    public CameraInfo Info => new() // FOR TESTING * DEBUGGING
    {
        MinZoom = _minZoom,
        ZoomStep = _zoomStep,
        RotationSpeed = _rotationSpeed,
        TranslationSpeed = _translationSpeed,
        AspectRatio = _aspectRatio,
        Position = _position,
        Rotation = _rotation,
        ZoomLevel = _zoomLevel
    };

    public struct CameraInfo // FOR TESTING & DEBUGGING
    {
        public float MinZoom;
        public float ZoomStep;
        public float RotationSpeed;
        public float TranslationSpeed;
        public float AspectRatio;
        public float2 Position;
        public float Rotation;
        public float ZoomLevel;
    }

    public CameraController(float aspectRatio)
    {
        _aspectRatio = aspectRatio;
        Camera = new OrthographicCamera(-_aspectRatio * _zoomLevel, _aspectRatio * _zoomLevel, -_zoomLevel, _zoomLevel);
    }

    public void OnUpdate(Timestep ts)
    {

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