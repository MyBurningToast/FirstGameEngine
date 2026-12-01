using Brutal.Numerics;
using Engine;
using Engine.Events;
using Engine.Renderer;

public class FreeCamera
{
    private const float MIN_ZOOM = 0.25f;
    private const float MAX_ZOOM = 200f;
    private const float TRANSLATION_SPEED = 1.5f;
    private const float ROTATION_SPEED = 90f;

    public OrthographicCamera Camera { get; }

    public float ZoomLevel // Half the visible height in world units
    {
        get => _zoomLevel;
        set
        {
            _zoomLevel = Math.Clamp(value, MIN_ZOOM, MAX_ZOOM);
            UpdateProjection();
        }
    }

    private readonly float _startZoom;
    private readonly float2 _startPosition;
    private float _aspectRatio;
    private float _zoomLevel;
    private float2 _position;
    private float _rotation;

    public FreeCamera(float zoomLevel = 5f, float2 position = default)
    {
        var window = Application.Instance.Window;
        _aspectRatio = (float)window.Width / window.Height;
        _startZoom = zoomLevel;
        _startPosition = position;
        _zoomLevel = zoomLevel;
        _position = position;

        Camera = new OrthographicCamera(-_aspectRatio * zoomLevel, _aspectRatio * zoomLevel, -zoomLevel, zoomLevel);
        Apply();
    }

    public void Reset()
    {
        _position = _startPosition;
        _rotation = 0f;
        ZoomLevel = _startZoom;
        Apply();
    }

    public void OnUpdate(Timestep ts)
    {
        if (Input.IsKeyPressed(KeyCode.R))
        {
            Reset();
            return;
        }

        // move the camera on its local axis
        var (sin, cos) = float.SinCos(float.DegreesToRadians(_rotation));
        var right = new float2(cos, sin);
        var up = new float2(-sin, cos);
        var step = TRANSLATION_SPEED * _zoomLevel * ts;

        if (Input.IsKeyPressed(KeyCode.A)) _position -= right * step;
        else if (Input.IsKeyPressed(KeyCode.D)) _position += right * step;

        if (Input.IsKeyPressed(KeyCode.S)) _position -= up * step;
        else if (Input.IsKeyPressed(KeyCode.W)) _position += up * step;

        if (Input.IsKeyPressed(KeyCode.Q)) _rotation += ROTATION_SPEED * ts;
        if (Input.IsKeyPressed(KeyCode.E)) _rotation -= ROTATION_SPEED * ts;

        Apply();
    }

    public void OnEvent(Event e)
    {
        var dispatcher = new EventDispatcher(e);
        dispatcher.Dispatch<MouseScrolledEvent>(OnMouseScrolled);
        dispatcher.Dispatch<WindowResizeEvent>(OnWindowResized);
    }

    private bool OnMouseScrolled(MouseScrolledEvent e)
    {
        ZoomLevel *= MathF.Pow(0.9f, e.YOffset);
        return false;
    }

    private bool OnWindowResized(WindowResizeEvent e)
    {
        _aspectRatio = (float)e.Width / e.Height;
        UpdateProjection();
        return false;
    }

    private void Apply()
    {
        Camera.Position = new float3(_position, 0f);
        Camera.Rotation = _rotation;
    }

    private void UpdateProjection() =>
        Camera.SetProjection(-_aspectRatio * _zoomLevel, _aspectRatio * _zoomLevel, -_zoomLevel, _zoomLevel);
}
