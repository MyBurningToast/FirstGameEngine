using Brutal;
using Brutal.VulkanApi;

namespace Engine.Renderer;

public sealed class IndexBuffer : IDisposable
{
    public int Count { get; }

    private readonly GpuBuffer _buffer;

    private IndexBuffer(GpuBuffer buffer, int count)
    {
        _buffer = buffer;
        Count = count;
    }

    public static IndexBuffer Create(ReadOnlySpan<uint> indices)
    {
        return new(GpuBuffer.Create("IndexBuffer", indices, VkBufferUsageFlags.IndexBufferBit), indices.Length);
    }

    public void Bind(CommandBuffer cb) => cb.BindIndexBuffer(_buffer.Handle, new ByteSize64(0), VkIndexType.UInt32);

    public void Dispose() => _buffer.Dispose();
}
