using Brutal;
using Brutal.Numerics;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace Engine.Renderer;

public static class Renderer
{
    private static float4x4 _viewProjection = float4x4.Identity;

    public static void BeginScene(OrthographicCamera camera) => _viewProjection = camera.ViewProjectionMatrix;

    public static void EndScene() { }

    public static void Submit(Pipeline pipeline, Texture2D texture, VertexBuffer vertexBuffer, IndexBuffer indexBuffer, float4x4 transform)
    {
        var cb = Application.Instance.Renderer.CurrentCommandBuffer;

        pipeline.Bind(cb);
        Span<VkDescriptorSet> descriptorSets = [texture.DescriptorSet];
        cb.BindDescriptorSets(VkPipelineBindPoint.Graphics, pipeline.Layout, 0, descriptorSets, []);
        cb.PushConstants(
            pipeline.Layout,
            VkShaderStageFlags.VertexBit,
            ByteSize.Zero,
            new PushConstants { ViewProjection = _viewProjection, Model = transform }
        );
        vertexBuffer.Bind(cb);
        indexBuffer.Bind(cb);
        RenderCommand.DrawIndexed(indexBuffer);
    }
}