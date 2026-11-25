using Brutal;
using Brutal.VulkanApi;

namespace Engine.Renderer;

public sealed class VertexBuffer : IDisposable
{
    private readonly GpuBuffer _buffer;

    private VertexBuffer(GpuBuffer buffer) => _buffer = buffer;

    public static VertexBuffer Create<T>(ReadOnlySpan<T> vertices) where T : unmanaged
    {
        return new(GpuBuffer.Create("VertexBuffer", vertices, VkBufferUsageFlags.VertexBufferBit));
    }

    public void Bind(CommandBuffer cb) => cb.BindVertexBuffers(0, [_buffer.Handle], [new ByteSize64(0)]);

    public void Dispose() => _buffer.Dispose();
}