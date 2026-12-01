using Brutal.Numerics;

namespace Engine.Renderer;

public sealed class OrthographicCamera
{
    public float4x4 ProjectionMatrix { get; private set; }
    public float4x4 ViewMatrix { get; private set; } = float4x4.Identity;
    public float4x4 ViewProjectionMatrix { get; private set; }

    /// <summary>The area of the world the camera can see, as an AABB. Rotating the camera makes the box larger than the screen</summary>
    public Aabb2D VisibleAabb { get; private set; }

    public float3 Position
    {
        get => _position;
        set
        {
            _position = value;
            RecalculateViewMatrix();
        }
    }

    /// <summary>Rotation around Z in degrees</summary>
    public float Rotation
    {
        get => _rotation;
        set
        {
            _rotation = value;
            RecalculateViewMatrix();
        }
    }

    private float3 _position;
    private float _rotation;
    private float _left, _right, _bottom, _top;

    public OrthographicCamera(float left, float right, float bottom, float top)
    {
        SetProjection(left, right, bottom, top);
    }

    public void SetProjection(float left, float right, float bottom, float top)
    {
        _left = left;
        _right = right;
        _bottom = bottom;
        _top = top;
        ProjectionMatrix = float4x4.CreateOrthographicOffCenter(left, right, bottom, top, -1f, 1f);
        RecalculateViewMatrix();
    }


    /// <summary>Converts a pixel position to a world position</summary>
    /// <param name="screenSize">Size in pixels of the area the camera draws into</param>
    public float2 ScreenToWorld(float2 pixel, float2 screenSize)
    {
        // 0 to 1 across the screen. y is flipped because pixels count down and the world counts up
        var u = pixel.X / screenSize.X;
        var v = 1f - pixel.Y / screenSize.Y;

        // the same rectangle the projection was built from, in the cameras own space
        var local = new float2(_left + u * (_right - _left), _bottom + v * (_top - _bottom));

        // the camera is rotated first and then moved, so do the same to the point
        var (sin, cos) = float.SinCos(float.DegreesToRadians(_rotation));
        return new float2(
            _position.X + local.X * cos - local.Y * sin,
            _position.Y + local.X * sin + local.Y * cos
        );
    }

    /// <summary>Converts a window pixel position to a world position</summary>
    public float2 ScreenToWorld(float2 pixel)
    {
        var window = Application.Instance.Window;
        return ScreenToWorld(pixel, new float2(window.Width, window.Height));
    }

    private void RecalculateViewMatrix()
    {
        // the view matrix moves the world opposite to the cameras pos and rotation (row vector order)
        ViewMatrix = float4x4.CreateTranslation(-_position) * float4x4.CreateRotationZ(-float.DegreesToRadians(_rotation));
        ViewProjectionMatrix = ViewMatrix * ProjectionMatrix;

        // find the world AABB of the rotated and translated camera view
        var (sin, cos) = float.SinCos(float.DegreesToRadians(_rotation));
        var halfWidth = (_right - _left) * 0.5f;
        var halfHeight = (_top - _bottom) * 0.5f;
        var localCenterX = (_left + _right) * 0.5f;
        var localCenterY = (_bottom + _top) * 0.5f;

        var center = new float2(
            _position.X + localCenterX * cos - localCenterY * sin,
            _position.Y + localCenterX * sin + localCenterY * cos
        );
        var extents = new float2(
            MathF.Abs(cos) * halfWidth + MathF.Abs(sin) * halfHeight,
            MathF.Abs(sin) * halfWidth + MathF.Abs(cos) * halfHeight
        );
        VisibleAabb = Aabb2D.FromCenter(center, extents);
    }
}
