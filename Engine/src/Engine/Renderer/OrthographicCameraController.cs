using Brutal.Numerics;
using Engine.Events;

namespace Engine.Renderer;

/// <summary>Moves, rotates and zooms an <see cref="OrthographicCamera"/>, and keeps its aspect ratio in sync with the window</summary>
public sealed class OrthographicCameraController
{
    private const float MIN_ZOOM = 0.25f;
    private const float ZOOM_STEP = 0.25f; // per scroll notch
    private const float ROTATION_SPEED = 180f; // degrees per second

    public OrthographicCamera Camera { get; }
    public float ZoomLevel
    {
        get => _zoomLevel;
        set
        {
            _zoomLevel = MathF.Max(value, MIN_ZOOM);
            UpdateProjection();
        }
    }
    public float TranslationSpeed { get; set; } = 5f;

    private readonly bool _rotationEnabled;
    private float _aspectRatio;
    private float _zoomLevel = 1f;
    private float2 _position;
    private float _rotation;

    public OrthographicCameraController(float aspectRatio, bool rotation = false)
    {
        _aspectRatio = aspectRatio;
        _rotationEnabled = rotation;
        Camera = new OrthographicCamera(-_aspectRatio * _zoomLevel, _aspectRatio * _zoomLevel, -_zoomLevel, _zoomLevel);
    }

    public void OnUpdate(Timestep ts)
    {
        // move on cameras local axes
        var (sin, cos) = float.SinCos(float.DegreesToRadians(_rotation));
        var right = new float2(cos, sin);
        var up = new float2(-sin, cos);
        var step = TranslationSpeed * _zoomLevel * ts;

        if (Input.IsKeyPressed(KeyCode.A)) _position -= right * step;
        else if (Input.IsKeyPressed(KeyCode.D)) _position += right * step;

        if (Input.IsKeyPressed(KeyCode.S)) _position -= up * step;
        else if (Input.IsKeyPressed(KeyCode.W)) _position += up * step;

        if (_rotationEnabled)
        {
            if (Input.IsKeyPressed(KeyCode.Q)) _rotation += ROTATION_SPEED * ts;
            if (Input.IsKeyPressed(KeyCode.E)) _rotation -= ROTATION_SPEED * ts;
            Camera.Rotation = _rotation;
        }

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
        ZoomLevel -= e.YOffset * ZOOM_STEP;
        return false;
    }

    private bool OnWindowResized(WindowResizeEvent e)
    {
        if (e.Width == 0 || e.Height == 0) return false; // minimised

        _aspectRatio = (float)e.Width / e.Height;
        UpdateProjection();
        return false;
    }

    private void UpdateProjection() =>
        Camera.SetProjection(-_aspectRatio * _zoomLevel, _aspectRatio * _zoomLevel, -_zoomLevel, _zoomLevel);
}