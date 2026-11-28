using Brutal.GlfwApi;
using Brutal.Numerics;
using Brutal.Strings;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace Engine.Renderer;

public sealed unsafe class VulkanContext : IDisposable
{
    public float4 ClearColor { get; set; } = new(0.1f, 0.1f, 0.1f, 1.0f);

    public DeviceEx Device { get; }
    public Queue GraphicsQueue { get; }
    public VkRenderPass RenderPass { get; private set; }
    public int MinImageCount { get; private set; }
    public int ImageCount => _images.Length;
    public CommandBuffer CurrentCommandBuffer { get; }

    public long FrameNumber { get; private set; }

    private readonly GlfwWindow _window;
    private readonly Instance _instance;
    private readonly VkSurfaceKHR _surface;
    private readonly PhysicalDevice _physicalDevice;
    private readonly int _queueFamily;

    private readonly VkCommandPool _commandPool;
    private readonly VkSemaphore _imageAvailable;
    private readonly VkFence _frameFence;

    private VkSwapchainKHR _swapchain;
    private VkSurfaceFormatKHR _surfaceFormat;
    private VkExtent2D _extent;
    private int2 _builtFramebufferSize;
    private VkImage[] _images = [];
    private VkImageView[] _imageViews = [];
    private VkFramebuffer[] _framebuffers = [];
    private VkSemaphore[] _renderFinished = [];

    private int _imageIndex;
    private bool _needsRebuild;
    private bool _renderPassCreated;

    private readonly bool _vsyncEnabled;

    public VulkanContext(GlfwWindow window, bool enableVsync)
    {
        _window = window;
        _vsyncEnabled = enableVsync;

        _instance = CreateInstance();
        Log.Core.Debug("Vulkan instance created");

        _surface = CreateSurface(_instance, window);
        Log.Core.Debug("Vulkan surface created");

        var physicalDevice = SelectPhysicalDevice(_instance, _surface);
        _physicalDevice = physicalDevice.Device;
        _queueFamily = physicalDevice.QueueFamily;
        Log.Core.Info($"GPU: {_physicalDevice.GetDeviceName()}");

        var logicalDevice = CreateLogicalDevice(_physicalDevice, _queueFamily);
        Device = logicalDevice.Device;
        GraphicsQueue = logicalDevice.GraphicsQueue;
        Log.Core.Debug("Vulkan logical device created");

        var commandResources = CreateCommandResources(Device, _queueFamily);
        _commandPool = commandResources.CommandPool;
        CurrentCommandBuffer = commandResources.CommandBuffer;
        Log.Core.Debug("Vulkan command resources created");

        var syncObjects = CreateSyncObjects(Device);
        _imageAvailable = syncObjects.ImageAvailable;
        _frameFence = syncObjects.FrameFence;
        Log.Core.Debug("Vulkan synchronisation objects created");

        CreateSwapchain(VkSwapchainKHR.NullHandle);
        Log.Core.Debug("Vulkan swapchain created");

        Log.Core.Info($"Vulkan context ready ({_extent.Width}x{_extent.Height}, {_images.Length} images)");
    }

    private static Instance CreateInstance()
    {
        var instanceExtensions = new HashSet<string>();
        VulkanHelpers.AddPlatformRequiredExtensions(instanceExtensions);
        VulkanHelpers.AddSurfaceExtensions(instanceExtensions);
        var glfwExtensions = Glfw.GetRequiredInstanceExtensions(out var glfwExtensionCount);
        for (var i = 0; i < glfwExtensionCount; i++)
            instanceExtensions.Add(Utf8.GetString(glfwExtensions[i]));

        var layers = new HashSet<string>();
#if DEBUG
        VulkanHelpers.AddValidationLayers(layers);
#endif

        return Vulkan.CreateInstance(
            new Instance.CreateInfo
            {
                AppInfo = new VkApplicationInfo { ApiVersion = (int)VulkanHelpers.Api.VERSION_1_3 },
                Flags = VulkanHelpers.GetPlatformRequiredInstanceCreateFlags(),
                EnabledExtensions = instanceExtensions,
                EnabledLayers = layers
            }
        );
    }

    private static VkSurfaceKHR CreateSurface(Instance instance, GlfwWindow window)
    {
        if (Glfw.CreateWindowSurface(instance.VkHandle, window, out var surfaceHandle) != (int)VkResult.Success)
            throw new InvalidOperationException("Failed to create a Vulkan surface for the window");

        return new VkSurfaceKHR((nint)surfaceHandle);
    }

    private static (PhysicalDevice Device, int QueueFamily) SelectPhysicalDevice(Instance instance, VkSurfaceKHR surface)
    {
        // prefer a discrete GPU, otherwise use the first compatible one
        PhysicalDevice? fallback = null;
        var fallbackQueueFamily = -1;
        foreach (var device in instance.PhysicalDevices)
        {
            var families = new VkQueueFamilyProperties[device.GetQueueFamilyProperties_Count()];
            device.GetQueueFamilyProperties_Write(families);

            var queueFamily = -1;
            // needs one queue family that can draw and present
            for (var i = 0; i < families.Length; i++)
            {
                var graphics = families[i].QueueFlags.HasFlag(VkQueueFlags.GraphicsBit);
                var present = device.GetSurfaceSupportKHR(i, surface);

                if (graphics && present)
                {
                    queueFamily = i;
                    break;
                }
            }

            if (queueFamily == -1)
                continue;

            if (device.GetProperties().DeviceType == VkPhysicalDeviceType.DiscreteGpu)
                return (device, queueFamily);

            if (fallback is null)
            {
                fallback = device;
                fallbackQueueFamily = queueFamily;
            }
        }

        return (fallback ?? throw new InvalidOperationException("No compatible Vulkan device found"), fallbackQueueFamily);
    }

    private static (DeviceEx Device, Queue GraphicsQueue) CreateLogicalDevice(PhysicalDevice physicalDevice, int queueFamily)
    {
        var deviceExtensions = new HashSet<string>();
        VulkanHelpers.AddSwapchainExtensions(deviceExtensions);
        VulkanHelpers.AddMandatoryIfSupportedDeviceExtensions(deviceExtensions, physicalDevice);

        var priority = 1f;
        var device = physicalDevice.CreateDevice(
            new DeviceEx.CreateInfo
            {
                Extensions = deviceExtensions,
                QueueCreateInfos =
                [
                    new VkDeviceQueueCreateInfo
                    {
                        QueueFamilyIndex = queueFamily,
                        QueueCount = 1,
                        QueuePriorities = &priority
                    }
                ]
            }
        );

        return (device, device.GetQueue(queueFamily, 0));
    }

    private static (VkCommandPool CommandPool, CommandBuffer CommandBuffer) CreateCommandResources(DeviceEx device, int queueFamily)
    {
        var commandPool = device.CreateCommandPool(
            new VkCommandPoolCreateInfo
            {
                QueueFamilyIndex = queueFamily,
                Flags = VkCommandPoolCreateFlags.ResetCommandBufferBit,
            },
            null
        );

        var commandBuffer = device.AllocateCommandBuffer(
            new VkCommandBufferAllocateInfo { CommandPool = commandPool, Level = VkCommandBufferLevel.Primary }
        );

        return (commandPool, commandBuffer);
    }

    private static (VkSemaphore ImageAvailable, VkFence FrameFence) CreateSyncObjects(DeviceEx device)
    {
        var imageAvailable = device.CreateSemaphore(new VkSemaphoreCreateInfo(), null);
        var frameFence = device.CreateFence(VkFenceCreateFlags.SignaledBit, null);
        return (imageAvailable, frameFence);
    }

    /// <summary>
    /// Acquires an image and opens the render pass.
    /// Returns false if nothing should be drawn this frame (window minimized or swapchain out of date).
    /// If true, you MUST call <see cref="EndFrame"/>.
    /// </summary>
    public bool BeginFrame()
    {
        var size = _window.FramebufferSize;
        if (size.X == 0 || size.Y == 0)
            return false;

        if (_needsRebuild || size.X != _builtFramebufferSize.X || size.Y != _builtFramebufferSize.Y)
            RecreateSwapchain();

        Device.WaitForFence(_frameFence, -1);

        try
        {
            var result = Device.AcquireNextImageKHR(_swapchain, -1, _imageAvailable, VkFence.NullHandle, out _imageIndex);
            if (result == VkResult.SuboptimalKHR)
                _needsRebuild = true; // still draw this frame, rebuild at start of next
        }
        catch (VkResultError e) when (e.Result == VkResult.ErrorOutOfDateKHR)
        {
            _needsRebuild = true;
            return false;
        }

        Device.ResetFences([_frameFence]);

        var cb = CurrentCommandBuffer;
        cb.Reset();
        cb.Begin(VkCommandBufferUsageFlags.OneTimeSubmitBit);

        var clear = new VkClearColorValue { Float32 = ClearColor };
        cb.BeginRenderPass(
            new VkRenderPassBeginInfo
            {
                RenderPass = RenderPass,
                Framebuffer = _framebuffers[_imageIndex],
                RenderArea = new VkRect2D(_extent),
                ClearValueCount = 1,
                ClearValues = (VkClearValue*)&clear
            },
            VkSubpassContents.Inline
        );

        // flips y so clip space is y-up
        cb.SetViewport(0, [new VkViewport { X = 0, Y = _extent.Height, Width = _extent.Width, Height = -_extent.Height, MaxDepth = 1 }]);
        cb.SetScissor(0, [new VkRect2D(_extent)]);
        FrameNumber++;
        return true;
    }

    public void EndFrame()
    {
        var cb = CurrentCommandBuffer;
        cb.EndRenderPass();
        cb.End();

        var signal = _renderFinished[_imageIndex];
        GraphicsQueue.Submit([_imageAvailable], [VkPipelineStageFlags.ColorAttachmentOutputBit], [cb], [signal], _frameFence);

        var swapchain = _swapchain;
        var index = _imageIndex;
        try
        {
            var result = GraphicsQueue.PresentKHR(
                new VkPresentInfoKHR
                {
                    WaitSemaphoreCount = 1,
                    WaitSemaphores = &signal,
                    SwapchainCount = 1,
                    Swapchains = &swapchain,
                    ImageIndices = &index,
                }
            );
            if (result == VkResult.SuboptimalKHR || result == VkResult.ErrorOutOfDateKHR)
                _needsRebuild = true;
        }
        catch (VkResultError e) when (e.Result == VkResult.ErrorOutOfDateKHR)
        {
            _needsRebuild = true;
        }
    }

    private void CreateSwapchain(VkSwapchainKHR oldSwapchain)
    {
        var capabilities = _physicalDevice.GetSurfaceCapabilitiesKHR(_surface);
        _builtFramebufferSize = _window.FramebufferSize;

        // CurrentExtent is -1 when the surface lets the swapchain pick its size
        var extent = capabilities.CurrentExtent;
        if (extent.Width == -1 && extent.Height == -1)
        {
            extent = new VkExtent2D(
                Math.Clamp(_builtFramebufferSize.X, capabilities.MinImageExtent.Width, capabilities.MaxImageExtent.Width),
                Math.Clamp(_builtFramebufferSize.Y, capabilities.MinImageExtent.Height, capabilities.MaxImageExtent.Height)
            );
        }
        _extent = extent;

        var imageCount = Math.Max(capabilities.MinImageCount, 2);
        if (capabilities.MaxImageCount > 0)
            imageCount = Math.Min(imageCount, capabilities.MaxImageCount);
        MinImageCount = imageCount;

        VkCompositeAlphaFlagsKHR[] alphaModes =
        [
            VkCompositeAlphaFlagsKHR.OpaqueBitKHR,
            VkCompositeAlphaFlagsKHR.PreMultipliedBitKHR,
            VkCompositeAlphaFlagsKHR.PostMultipliedBitKHR,
            VkCompositeAlphaFlagsKHR.InheritBitKHR,
        ];
        var compositeAlpha = alphaModes.First(mode => (capabilities.SupportedCompositeAlpha & mode) != 0);

        // after picking format it should not change on resize
        if (!_renderPassCreated)
        {
            Span<VkSurfaceFormatKHR> formats = stackalloc VkSurfaceFormatKHR[_physicalDevice.GetSurfaceFormatsKHR_Count(_surface)];
            _physicalDevice.GetSurfaceFormatsKHR_Write(_surface, formats);
            _surfaceFormat = formats[0];
        }

        var presentMode = _vsyncEnabled ? VkPresentModeKHR.FifoKHR : VkPresentModeKHR.ImmediateKHR;
        _swapchain = Device.CreateSwapchainKHR(
            new VkSwapchainCreateInfoKHR
            {
                Surface = _surface,
                MinImageCount = imageCount,
                ImageFormat = _surfaceFormat.Format,
                ImageColorSpace = _surfaceFormat.ColorSpace,
                ImageExtent = extent,
                ImageArrayLayers = 1,
                ImageUsage = VkImageUsageFlags.ColorAttachmentBit,
                ImageSharingMode = VkSharingMode.Exclusive,
                PreTransform = capabilities.CurrentTransform,
                CompositeAlpha = compositeAlpha,
                PresentMode = presentMode,
                Clipped = true,
                OldSwapchain = oldSwapchain,
            },
            null
        );

        _images = new VkImage[Device.GetSwapchainImagesKHR_Count(_swapchain)];
        Device.GetSwapchainImagesKHR_Write(_swapchain, _images);

        CreateRenderPass();
        CreateSwapchainImageResources(extent);
    }

    private void CreateRenderPass()
    {
        if (_renderPassCreated)
            return;

        var attachment = new VkAttachmentDescription
        {
            Format = _surfaceFormat.Format,
            Samples = VkSampleCountFlags._1Bit,
            LoadOp = VkAttachmentLoadOp.Clear,
            StoreOp = VkAttachmentStoreOp.Store,
            StencilLoadOp = VkAttachmentLoadOp.DontCare,
            StencilStoreOp = VkAttachmentStoreOp.DontCare,
            InitialLayout = VkImageLayout.Undefined,
            FinalLayout = VkImageLayout.PresentSrcKHR, // no manual image transitions are needed
        };
        var colorRef = new VkAttachmentReference { Attachment = 0, Layout = VkImageLayout.ColorAttachmentOptimal };
        var subpass = new VkSubpassDescription
        {
            PipelineBindPoint = VkPipelineBindPoint.Graphics,
            ColorAttachmentCount = 1,
            ColorAttachments = &colorRef,
        };
        var dependency = new VkSubpassDependency
        {
            SrcSubpass = VK.SUBPASS_EXTERNAL,
            DstSubpass = 0,
            SrcStageMask = VkPipelineStageFlags.ColorAttachmentOutputBit,
            DstStageMask = VkPipelineStageFlags.ColorAttachmentOutputBit,
            SrcAccessMask = 0,
            DstAccessMask = VkAccessFlags.ColorAttachmentWriteBit,
        };

        RenderPass = Device.CreateRenderPass(
            new VkRenderPassCreateInfo
            {
                AttachmentCount = 1,
                Attachments = &attachment,
                SubpassCount = 1,
                Subpasses = &subpass,
                DependencyCount = 1,
                Dependencies = &dependency,
            },
            null
        );
        _renderPassCreated = true;
    }

    private void CreateSwapchainImageResources(VkExtent2D extent)
    {
        var colorRange = new VkImageSubresourceRange
        {
            AspectMask = VkImageAspectFlags.ColorBit,
            LevelCount = 1,
            LayerCount = 1,
        };

        _imageViews = new VkImageView[_images.Length];
        _framebuffers = new VkFramebuffer[_images.Length];
        _renderFinished = new VkSemaphore[_images.Length];

        for (var i = 0; i < _images.Length; i++)
        {
            _imageViews[i] = Device.CreateImageView(
                new VkImageViewCreateInfo
                {
                    Image = _images[i],
                    ViewType = VkImageViewType._2D,
                    Format = _surfaceFormat.Format,
                    SubresourceRange = colorRange,
                },
                null
            );

            var view = _imageViews[i];
            _framebuffers[i] = Device.CreateFramebuffer(
                new VkFramebufferCreateInfo
                {
                    RenderPass = RenderPass,
                    AttachmentCount = 1,
                    Attachments = &view,
                    Width = extent.Width,
                    Height = extent.Height,
                    Layers = 1,
                },
                null
            );

            _renderFinished[i] = Device.CreateSemaphore(new VkSemaphoreCreateInfo(), null);
        }
    }

    private void RecreateSwapchain()
    {
        Device.WaitIdle();

        DestroySwapchainResources();
        var old = _swapchain;
        CreateSwapchain(old);
        Device.DestroySwapchainKHR(old, null);

        _needsRebuild = false;
        Log.Core.Debug($"Swapchain recreated ({_extent.Width}x{_extent.Height})");
    }

    private void DestroySwapchainResources()
    {
        foreach (var fb in _framebuffers) Device.DestroyFramebuffer(fb, null);
        foreach (var view in _imageViews) Device.DestroyImageView(view, null);
        foreach (var sem in _renderFinished) Device.DestroySemaphore(sem, null);
        _framebuffers = [];
        _imageViews = [];
        _renderFinished = [];
    }

    public void Dispose()
    {
        Device.WaitIdle();

        DestroySwapchainResources();
        Device.DestroySwapchainKHR(_swapchain, null);
        Device.DestroyRenderPass(RenderPass, null);
        Device.DestroyFence(_frameFence, null);
        Device.DestroySemaphore(_imageAvailable, null);
        Device.DestroyCommandPool(_commandPool, null);
        _instance.DestroySurfaceKHR(_surface, null);

        Device.Dispose();
        _instance.Dispose();
        Log.Core.Info("Vulkan context destroyed");
    }
}
