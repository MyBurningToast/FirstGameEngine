using Brutal;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace Engine.Renderer;

public sealed unsafe class Pipeline : IDisposable
{
    private readonly DeviceEx _device;
    private readonly VkPipelineLayout _layout;
    private readonly VkPipeline _handle;

    internal VkPipelineLayout Layout => _layout;

    // Generates vertex attributes by reflecting over TVertex's fields
    public static Pipeline Create<TVertex>(Shader shader) where TVertex : unmanaged
    {
        return new(shader, VertexInput.For<TVertex>());
    }

    private Pipeline(Shader shader, VertexInput vertexInput)
    {
        var renderer = Application.Instance.Renderer;
        _device = renderer.Device;

        var viewportState = new VkPipelineViewportStateCreateInfo { ViewportCount = 1, ScissorCount = 1 };
        var dynamicStates = stackalloc VkDynamicState[] { VkDynamicState.Viewport, VkDynamicState.Scissor };
        var dynamicState = new VkPipelineDynamicStateCreateInfo { DynamicStateCount = 2, DynamicStates = dynamicStates };

        var pushConstants = new VkPushConstantRange
        {
            StageFlags = VkShaderStageFlags.VertexBit,
            Offset = ByteSize.Zero,
            Size = ByteSize.Of<PushConstants>(1),
        };

        // set 0 is the texture (see Texture2D)
        _layout = _device.CreatePipelineLayout([Texture2D.DescriptorSetLayout.Handle], [pushConstants], null);
        _handle = _device.CreateGraphicsPipeline(
            VkPipelineCache.NullHandle,
            new VkGraphicsPipelineCreateInfo
            {
                StageCount = shader.Stages.Count,
                Stages = shader.Stages,
                VertexInputState = vertexInput,
                InputAssemblyState = Presets.InputAssembly.TriangleList,
                ViewportState = &viewportState,
                RasterizationState = Presets.Rasterization.Fill.CullNone,
                MultisampleState = Presets.Multisample.None,
                ColorBlendState = Presets.BlendState.BlendColorAlpha,
                DynamicState = &dynamicState,
                Layout = _layout,
                RenderPass = renderer.RenderPass,
                Subpass = 0,
            },
            null
        );
        Log.Core.Trace("Pipeline created");
    }

    public void Bind(CommandBuffer cb) => cb.BindPipeline(VkPipelineBindPoint.Graphics, _handle);

    public void Dispose()
    {
        _device.DestroyPipeline(_handle, null);
        _device.DestroyPipelineLayout(_layout, null);
        Log.Core.Trace("Pipeline destroyed");
    }
}