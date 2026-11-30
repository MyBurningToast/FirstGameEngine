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

    /// <summary>An empty buffer for <paramref name="vertexCount"/> vertices that is filled with <see cref="SetData{T}"/></summary>
    public static VertexBuffer CreateDynamic<T>(int vertexCount) where T : unmanaged
    {
        return new(GpuBuffer.CreateDynamic("DynamicVertexBuffer", ByteSize.Of<T>(vertexCount), VkBufferUsageFlags.VertexBufferBit));
    }

    /// <summary>Writes vertices starting at <paramref name="vertexOffset"/>. Only valid for dynamic buffers</summary>
    public void SetData<T>(ReadOnlySpan<T> vertices, int vertexOffset = 0) where T : unmanaged => _buffer.SetData(vertices, vertexOffset);

    public void Bind(CommandBuffer cb) => cb.BindVertexBuffers(0, [_buffer.Handle], [new ByteSize64(0)]);

    public void Dispose() => _buffer.Dispose();
}