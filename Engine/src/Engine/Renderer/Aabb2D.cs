using Brutal.Numerics;

namespace Engine.Renderer;

/// <summary>Axis-aligned bounding box in world space</summary>
public readonly record struct Aabb2D(float2 Min, float2 Max)
{
    public static Aabb2D FromCenter(float2 center, float2 halfSize) => new(center - halfSize, center + halfSize);

    /// <summary>
    /// The smallest AABB that contains a quad, including when it is rotated.
    /// Pass it to <see cref="Renderer2D.IsVisible(Aabb2D)"/> to check whether a quad is on screen before drawing it
    /// </summary>
    /// <param name="rotation">In radians, the same as DrawRotatedQuad</param>
    public static Aabb2D ForQuad(float2 center, float2 size, float rotation = 0f)
    {
        var half = new float2(MathF.Abs(size.X) * 0.5f, MathF.Abs(size.Y) * 0.5f);
        if (rotation != 0f)
        {
            // size of the AABB that fits around the tilted quad
            var (sin, cos) = float.SinCos(rotation);
            half = new float2(
                MathF.Abs(cos) * half.X + MathF.Abs(sin) * half.Y,
                MathF.Abs(sin) * half.X + MathF.Abs(cos) * half.Y
            );
        }
        return FromCenter(center, half);
    }

    /// <summary>True if the two AABBs touch or overlap</summary>
    public bool Overlaps(Aabb2D other) =>
        Min.X <= other.Max.X && Max.X >= other.Min.X &&
        Min.Y <= other.Max.Y && Max.Y >= other.Min.Y;
}
