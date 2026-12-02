using Brutal;
using Brutal.StbApi;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace ToastEngine;

public sealed unsafe class Texture2D
{
    private const int MAX_TEXTURES = 256;

    public int Width { get; }
    public int Height { get; }

    internal VkDescriptorSet DescriptorSet { get; }
    internal static DescriptorSetLayoutEx DescriptorSetLayout => _setLayout ??= CreateSetLayout();
    private static DescriptorSetLayoutEx? _setLayout;
    private static DescriptorPoolEx? _pool;
    private static readonly List<Texture2D> _live = []; // every texture that has not been destroyed yet
    private static readonly Dictionary<string, Texture2D> _cache = []; // full path -> texture

    internal bool Destroyed { get; private set; }
    private string? _cachePath; // null for textures made with Create() instead of Load()

    private readonly DeviceEx _device;
    private readonly ImageEx _image;
    private readonly ImageViewEx _view;
    private readonly VkSampler _sampler;
    private readonly string _name;

    private Texture2D(int width, int height, string name, ImageEx image, ImageViewEx view, VkSampler sampler, VkDescriptorSet descriptorSet)
    {
        Width = width;
        Height = height;
        _name = name;
        _device = Application.Instance.Renderer.Device;
        _image = image;
        _view = view;
        _sampler = sampler;
        DescriptorSet = descriptorSet;
    }

    /// <summary>
    /// Loads an image file. (0, 0) in texture coordinates is the top left of the image.
    /// <para>Loading the same path again returns the same texture. Textures are automaticly freed at shutdown, to free it earlier use <see cref="Unload(string)"/></para>
    /// </summary>
    public static Texture2D Load(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (_cache.TryGetValue(fullPath, out var cached))
            return cached;

        if (!File.Exists(path))
            throw new FileNotFoundException($"Texture not found: {Path.GetFullPath(path)}", path);

        using var image = Stb.Load(path, 4); // 4 will alwyas give RGBA
        if (image.IsNull())
        {
            Stb.TryGetFailureReason(out var reason);
            throw new InvalidOperationException($"Could not load texture '{path}': {reason}");
        }

        var texture = Create(image.Width, image.Height, image.AsSpan(), Path.GetFileName(path));
        texture._cachePath = fullPath;
        _cache.Add(fullPath, texture);
        return texture;
    }

    /// <summary>Loads an image from encoded image data in memory. Not cached, free it with <see cref="Unload(Texture2D)"/></summary>
    public static Texture2D LoadFromMemory(ReadOnlySpan<byte> data, string name = "Texture")
    {
        using var image = Stb.LoadFromMemory(data, 4); // 4 will always give RGBA
        if (image.IsNull())
        {
            Stb.TryGetFailureReason(out var reason);
            throw new InvalidOperationException($"Could not load texture '{name}': {reason}");
        }

        return Create(image.Width, image.Height, image.AsSpan(), name);
    }

    /// <summary>Creates a texture from tightly packed 8-bit RGBA pixels</summary>
    public static Texture2D Create(int width, int height, ReadOnlySpan<byte> rgbaPixels, string name = "Texture")
    {
        if (rgbaPixels.Length != width * height * 4)
            throw new ArgumentException($"Expected {width * height * 4} bytes of RGBA data for {width}x{height}, got {rgbaPixels.Length}");

        var renderer = Application.Instance.Renderer;
        var device = renderer.Device;

        // UNorm instead of sRGB because the swapchain format is chosen without gamma handling, so the colours pass through as they are in the file
        var image = device.CreateImage(
            new ImageEx.CreateInfo
            {
                Name = name,
                ImageType = VkImageType._2D,
                ImageFormat = VkFormat.R8G8B8A8UNorm,
                ImageExtent = new VkExtent3D
                {
                    Width = width,
                    Height = height,
                    Depth = 1,
                },
                ImageMipLevels = 1,
                ImageArrayLayers = 1,
                ImageSamples = VkSampleCountFlags._1Bit,
                ImageTiling = VkImageTiling.Optimal,
                ImageUsage = VkImageUsageFlags.SampledBit | VkImageUsageFlags.TransferDstBit,
                ImageSharingMode = VkSharingMode.Exclusive,
                ImageInitialLayout = VkImageLayout.Undefined,
                AllocRequiredProperties = VkMemoryPropertyFlags.DeviceLocalBit,
            }
        );

        Upload(renderer, image, name, width, height, rgbaPixels);

        var view = image.CreateImageView(VkImageViewType._2D, image.GetFullRange(VkImageAspectFlags.ColorBit), null);

        var sampler = device.CreateSampler(
            new VkSamplerCreateInfo // TODO: add texture filter configurable settings. these are good defaults for pixle art game
            {
                MagFilter = VkFilter.Nearest,
                MinFilter = VkFilter.Nearest,
                MipmapMode = VkSamplerMipmapMode.Nearest,
                AddressModeU = VkSamplerAddressMode.ClampToEdge, // TODO: this breaks tiling factor > 1
                AddressModeV = VkSamplerAddressMode.ClampToEdge,
                AddressModeW = VkSamplerAddressMode.ClampToEdge,
                MinLod = 0f, // restict sampling to the original texture
                MaxLod = 0f,
                MaxAnisotropy = 1f,
            },
            null
        );

        var descriptorSet = device.AllocateDescriptorSet(GetPool(), DescriptorSetLayout);
        var imageInfo = new VkDescriptorImageInfo
        {
            Sampler = sampler,
            ImageView = view.VkImageView,
            ImageLayout = VkImageLayout.ShaderReadOnlyOptimal,
        };
        device.UpdateDescriptorSets(
            [
                new VkWriteDescriptorSet
                {
                    DstSet = descriptorSet,
                    DescriptorCount = 1,
                    DescriptorType = VkDescriptorType.CombinedImageSampler,
                    ImageInfo = &imageInfo,
                },
            ],
            []
        );

        Log.Core.Trace($"Texture '{name}' created ({width}x{height})");
        var texture = new Texture2D(width, height, name, image, view, sampler, descriptorSet);
        _live.Add(texture);
        return texture;
    }

    // Copies the pixels through a staging buffer and leaves the image ready to be sampled by fragment shaders
    // Blocks until the GPU is done, which is fine for loading but not for something done every frame
    private static void Upload(VulkanContext renderer, ImageEx image, string name, int width, int height, ReadOnlySpan<byte> pixels)
    {
        var device = renderer.Device;
        var queue = renderer.GraphicsQueue;

        var staging = device.CreateBuffer(
            new BufferEx.CreateInfo
            {
                Name = $"{name} staging",
                BufferSize = ByteSize.Of(pixels),
                BufferUsage = VkBufferUsageFlags.TransferSrcBit,
                AllocRequiredProperties = VkMemoryPropertyFlags.HostCoherentBit | VkMemoryPropertyFlags.HostVisibleBit,
            }
        );
        using (var mapped = staging.Map())
            pixels.CopyTo(mapped.AsSpan<byte>());

        var pool = device.CreateCommandPool(
            new VkCommandPoolCreateInfo { QueueFamilyIndex = queue.Family, Flags = VkCommandPoolCreateFlags.TransientBit },
            null
        );
        var cb = device.AllocateCommandBuffer(new VkCommandBufferAllocateInfo { CommandPool = pool, Level = VkCommandBufferLevel.Primary });

        var range = new VkImageSubresourceRange
        {
            AspectMask = VkImageAspectFlags.ColorBit,
            LevelCount = 1,
            LayerCount = 1,
        };

        cb.Begin(VkCommandBufferUsageFlags.OneTimeSubmitBit);

        // undefined -> transfer destination
        cb.PipelineBarrier(
            VkPipelineStageFlags.TopOfPipeBit,
            VkPipelineStageFlags.TransferBit,
            VkDependencyFlags.None,
            [],
            [],
            [
                new VkImageMemoryBarrier
                {
                    DstAccessMask = VkAccessFlags.TransferWriteBit,
                    OldLayout = VkImageLayout.Undefined,
                    NewLayout = VkImageLayout.TransferDstOptimal,
                    SrcQueueFamilyIndex = VK.QUEUE_FAMILY_IGNORED,
                    DstQueueFamilyIndex = VK.QUEUE_FAMILY_IGNORED,
                    Image = image.VkImage,
                    SubresourceRange = range,
                },
            ]
        );

        cb.CopyBufferToImage(
            staging.VkBuffer,
            image.VkImage,
            VkImageLayout.TransferDstOptimal,
            [
                new VkBufferImageCopy
                {
                    ImageSubresource = new VkImageSubresourceLayers { AspectMask = VkImageAspectFlags.ColorBit, LayerCount = 1 },
                    ImageExtent = new VkExtent3D
                    {
                        Width = width,
                        Height = height,
                        Depth = 1,
                    },
                },
            ]
        );

        // transfer destination -> readable from fragment shaders
        cb.PipelineBarrier(
            VkPipelineStageFlags.TransferBit,
            VkPipelineStageFlags.FragmentShaderBit,
            VkDependencyFlags.None,
            [],
            [],
            [
                new VkImageMemoryBarrier
                {
                    SrcAccessMask = VkAccessFlags.TransferWriteBit,
                    DstAccessMask = VkAccessFlags.ShaderReadBit,
                    OldLayout = VkImageLayout.TransferDstOptimal,
                    NewLayout = VkImageLayout.ShaderReadOnlyOptimal,
                    SrcQueueFamilyIndex = VK.QUEUE_FAMILY_IGNORED,
                    DstQueueFamilyIndex = VK.QUEUE_FAMILY_IGNORED,
                    Image = image.VkImage,
                    SubresourceRange = range,
                },
            ]
        );

        cb.End();

        var fence = device.CreateFence(VkFenceCreateFlags.None, null);
        queue.Submit([], [], [cb], [], fence);
        device.WaitForFence(fence, -1);

        device.DestroyFence(fence, null);
        device.DestroyCommandPool(pool, null);
        staging.Dispose();
    }

    private static DescriptorSetLayoutEx CreateSetLayout()
    {
        var binding = new VkDescriptorSetLayoutBinding
        {
            Binding = 0,
            DescriptorType = VkDescriptorType.CombinedImageSampler,
            DescriptorCount = 1,
            StageFlags = VkShaderStageFlags.FragmentBit,
        };

        return Application.Instance.Renderer.Device.CreateDescriptorSetLayout
            (new DescriptorSetLayoutEx.CreateInfo { Bindings = [binding] }, null);
    }

    private static DescriptorPoolEx GetPool()
    {
        return _pool ??= Application.Instance.Renderer.Device.CreateDescriptorPool(
            new DescriptorPoolEx.CreateInfo
            {
                Flags = VkDescriptorPoolCreateFlags.FreeDescriptorSetBit,
                MaxSets = MAX_TEXTURES,
                PoolSizes = [new VkDescriptorPoolSize { Type = VkDescriptorType.CombinedImageSampler, DescriptorCount = MAX_TEXTURES }],
            },
            null
        );
    }

    // frees every texture still alive, call after the layers are gone and before ReleaseSharedResources
    internal static void DestroyAll()
    {
        foreach (var texture in _live.ToArray())
            texture.Destroy();
        _cache.Clear();
    }

    /// <summary>Frees a texture from <see cref="Load"/>. Will stall the gpu</summary>
    public static void Unload(string path) // TODO: make non blocking
    {
        var fullPath = Path.GetFullPath(path);
        if (!_cache.TryGetValue(fullPath, out var texture))
        {
            Log.Core.Error($"Texture '{fullPath}' is not loaded");
            return;
        }
        Unload(texture);
    }

    /// <inheritdoc cref="Unload(string)"/>
    public static void Unload(Texture2D texture)
    {
        Application.Instance.Renderer.Device.WaitIdle();
        if (texture._cachePath != null) // textures from Create have no path
            _cache.Remove(texture._cachePath);
        texture.Destroy();
    }

    // Destroys the shared layout and pool
    internal static void ReleaseSharedResources()
    {
        Application.Instance.Renderer.Device.WaitIdle();

        _pool?.Dispose();
        _setLayout?.Dispose();
        _pool = null;
        _setLayout = null;
    }

    internal void Destroy()
    {
        if (!_live.Remove(this))
        {
            Log.Core.Error($"Texture '{_name}' was already destroyed");
            return;
        }

        Destroyed = true;
        _device.FreeDescriptorSets(_pool!, [DescriptorSet]);
        _device.DestroySampler(_sampler, null);
        _view.Dispose();
        _image.Dispose();
        Log.Core.Trace($"Texture '{_name}' destroyed");
    }
}
