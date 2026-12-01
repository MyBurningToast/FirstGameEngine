using Brutal.Numerics;
using System.Runtime.InteropServices;

namespace Engine.Renderer;

[StructLayout(LayoutKind.Sequential)]
internal struct PushConstants
{
    public float4x4 ViewProjection; // 64 bytes
    public float4x4 Model; // 64 bytes
}
