using Brutal;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;
using System.Drawing;

namespace Engine.Renderer;

// TODO: staging uploads (currently only host visable)
internal sealed class GpuBuffer : IDisposable
{
    public VkBuffer Handle => _buffer.VkBuffer;

    private readonly BufferEx _buffer;
    private readonly string _name;
    private readonly MappedMemory _mapped; // only set for dynamic buffers, which stay mapped
    private readonly bool _isDynamic;

    private GpuBuffer(BufferEx buffer, string name)
    {
        _buffer = buffer;
        _name = name;
    }

    private GpuBuffer(BufferEx buffer, string name, MappedMemory mapped) : this(buffer, name)
    {
        _mapped = mapped;
        _isDynamic = true;
    }

    /// <summary>An empty buffer the CPU can write to at any time with <see cref="SetData{T}"/>.</summary>
    public static GpuBuffer CreateDynamic(string name, ByteSize size, VkBufferUsageFlags usage)
    {
        var buffer = Application.Instance.Renderer.Device.CreateBuffer(
            new BufferEx.CreateInfo
            {
                Name = name,
                BufferSize = size,
                BufferUsage = usage,
                AllocRequiredProperties = VkMemoryPropertyFlags.HostCoherentBit | VkMemoryPropertyFlags.HostVisibleBit,
            }
        );

        Log.Core.Trace($"Dynamic buffer '{name}' created ({size})");
        return new GpuBuffer(buffer, name, buffer.Map());
    }

    /// <summary>Writes into a dynamic buffer. The GPU must not be reading that part of the buffer.</summary>
    public void SetData<T>(ReadOnlySpan<T> data, int elementOffset) where T : unmanaged
    {
        if (!_isDynamic)
            throw new InvalidOperationException($"Buffer '{_name}' is not dynamic");

        data.CopyTo(_mapped.AsSpan<T>()[elementOffset..]);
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
        if (_isDynamic) _mapped.Dispose();
        _buffer.Dispose();
    }
}