using Brutal.Numerics;

namespace Engine.Renderer;

public sealed class OrthographicCamera
{
    public float4x4 ProjectionMatrix { get; private set; }
    public float4x4 ViewMatrix { get; private set; } = float4x4.Identity;
    public float4x4 ViewProjectionMatrix { get; private set; }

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

    public OrthographicCamera(float left, float right, float bottom, float top)
    {
        SetProjection(left, right, bottom, top);
    }

    public void SetProjection(float left, float right, float bottom, float top)
    {
        ProjectionMatrix = float4x4.CreateOrthographicOffCenter(left, right, bottom, top, -1f, 1f);
        RecalculateViewMatrix();
    }

    private void RecalculateViewMatrix()
    {
        // the view matrix moves the world opposite to the cameras pos and rotation (row vector order)
        ViewMatrix = float4x4.CreateTranslation(-_position) * float4x4.CreateRotationZ(-float.DegreesToRadians(_rotation));
        ViewProjectionMatrix = ViewMatrix * ProjectionMatrix;
    }
}