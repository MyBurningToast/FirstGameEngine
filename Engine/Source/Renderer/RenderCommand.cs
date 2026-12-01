using Brutal.Numerics;
using Brutal.VulkanApi;

namespace Engine.Renderer;

/// <summary>
/// Thin layer over the command buffer
/// </summary>
public static class RenderCommand
{
    public static void SetClearColor(float4 color)
    {
        Application.Instance.Renderer.ClearColor = color;
    }

    public static void DrawIndexed(IndexBuffer indexBuffer)
    {
        Application.Instance.Renderer.CurrentCommandBuffer.DrawIndexed(indexBuffer.Count, 1, 0, 0, 0);
    }

    /// <summary>Draws indexCount indices, with vertexOffset added to each index</summary>
    public static void DrawIndexed(IndexBuffer indexBuffer, int indexCount, int vertexOffset)
    {
        Application.Instance.Renderer.CurrentCommandBuffer.DrawIndexed(indexCount, 1, 0, vertexOffset, 0);
    }

}

