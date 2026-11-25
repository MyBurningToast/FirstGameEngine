using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace Engine.Renderer;

// TODO: staging uploads (currently only host visable)
internal sealed class GpuBuffer : IDisposable
{
    public VkBuffer Handle => _buffer.VkBuffer;

    private readonly BufferEx _buffer;
    private readonly string _name;

    private GpuBuffer(BufferEx buffer, string name)
    {
        _buffer = buffer;
        _name = name;
    }

    public static GpuBuffer Create<T>(string name, ReadOnlySpan<T> data, VkBufferUsageFlags usage) where T : unmanaged
    {
        if (data.IsEmpty)
            throw new ArgumentException("Cant create a gpu buffer from empty data");

        var buffer = Application.Instance.Renderer.Device.CreateBuffer(
            new BufferEx.CreateInfo
            {
                Name = name,
                BufferSize = Brutal.ByteSize.Of(data),
                BufferUsage = usage,
                AllocRequiredProperties = VkMemoryPropertyFlags.HostCoherentBit | VkMemoryPropertyFlags.HostVisibleBit,
            }
        );

        using var mapped = buffer.Map();
        data.CopyTo(mapped.AsSpan<T>());

        Log.Core.Trace($"Buffer '{name}' created ({buffer.BufferSize})");
        return new GpuBuffer(buffer, name);
    }

    public void Dispose()
    {
        Log.Core.Trace($"Buffer '{_name}' destroyed");
        _buffer.Dispose();
    }
}