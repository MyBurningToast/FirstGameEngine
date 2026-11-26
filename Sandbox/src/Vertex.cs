using Brutal.Numerics;

public struct Vertex(float3 position, float4 color, float2 texCoord)
{
    public float3 Position = position;
    public float4 Color = color;
    public float2 TexCoord = texCoord;
}