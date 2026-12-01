using Brutal;
using Brutal.Numerics;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace Engine.Renderer;

/// <summary>
/// Batched quad renderer
/// <para>DrawQuad only fills in vertices on the CPU.The quads are drawn at the end of the scene,
/// in one draw call per run of quads that share a texture</para>
/// <para>Quads draw in the order they were submitted, there is no depth test</para>
/// </summary>
public static class Renderer2D
{
    /// <summary>For testing, draws every quad in its own draw call</summary>
    public static bool DisableBatching { get; set; }
    /// <summary>For testing, draws quads that are off screen too</summary>
    public static bool DisableCulling { get; set; }

    public readonly record struct Statistics(int DrawCalls, int QuadCount, int CulledQuads)
    {
        public int VertexCount => QuadCount * 4;
        public int IndexCount => QuadCount * 6;
    }

    // per frame (not per draw call)
    // every batch gets its own part of the vertex buffer (see Flush)
    private const int MAX_QUADS = 20_000;
    private const int MAX_VERTICES = MAX_QUADS * 4;
    private const int MAX_INDICES = MAX_QUADS * 6;

    private struct QuadVertex
    {
        public float3 Position;
        public float4 Color;
        public float2 TexCoord;
    }

    public static Statistics Stats => new(_drawCalls, _quadCount, _culledQuads);

    /// <summary>The camera's visible area. Only valid between BeginScene and EndScene</summary>
    public static Aabb2D VisibleAabb => _visibleAabb;

    private static Shader _shader;
    private static Pipeline _pipeline;
    private static VertexBuffer _vertexBuffer;
    private static IndexBuffer _indexBuffer;
    private static Texture2D _whiteTexture;

    private static QuadVertex[] _vertices; // CPU copy of everything drawn this frame
    private static int _frameVertexCount; // vertices written this frame, across every batch
    private static int _batchStart; // where the current batch starts in the vertex array
    private static Texture2D? _batchTexture;

    private static float4x4 _viewProjection;
    private static long _frame = -1;
    private static bool _overflowWarned;
    private static int _drawCalls;
    private static int _quadCount;
    private static int _culledQuads;
    private static Aabb2D _visibleAabb;

    private static readonly float4 _white = new(1f, 1f, 1f, 1f);
    private static readonly float2 _uvMin = new(0f, 0f);
    private static readonly float2 _uvOne = new(1f, 1f);

    public static void Init()
    {
        _shader = Shader.CompileEmbedded("Renderer2D.vert", "Renderer2D.frag");
        _pipeline = Pipeline.Create<QuadVertex>(_shader);

        _vertices = new QuadVertex[MAX_VERTICES];
        _vertexBuffer = VertexBuffer.CreateDynamic<QuadVertex>(MAX_VERTICES);

        var indices = new uint[MAX_INDICES];
        uint offset = 0;
        for (var i = 0; i < MAX_INDICES; i += 6)
        {
            indices[i + 0] = offset + 0;
            indices[i + 1] = offset + 1;
            indices[i + 2] = offset + 2;
            indices[i + 3] = offset + 2;
            indices[i + 4] = offset + 3;
            indices[i + 5] = offset + 0;
            offset += 4;
        }
        _indexBuffer = IndexBuffer.Create(indices);

        _whiteTexture = Texture2D.Create(1, 1, [255, 255, 255, 255], "White");
        Log.Core.Info("Renderer2D initialised");
    }

    public static void Shutdown()
    {
        Application.Instance.Renderer.Device.WaitIdle();

        _whiteTexture.Destroy();
        _indexBuffer.Dispose();
        _vertexBuffer.Dispose();
        _pipeline.Dispose();
        _shader.Dispose();
    }

    public static void BeginScene(OrthographicCamera camera)
    {
        _viewProjection = camera.ViewProjectionMatrix;
        _visibleAabb = camera.VisibleAabb;

        // multiple scenes can draw in one frame, only the first one resets the vertex offset
        var frame = Application.Instance.Renderer.FrameNumber;
        if (frame != _frame)
        {
            _frame = frame;
            _frameVertexCount = 0;
            _overflowWarned = false;
        }

        _batchStart = _frameVertexCount;
        _batchTexture = null;
    }

    public static void EndScene() => Flush();

    public static void ResetStats()
    {
        _drawCalls = 0;
        _quadCount = 0;
        _culledQuads = 0;
    }
    
    /// <summary>False if the AABB is completely outside the camera</summary>
    public static bool IsVisible(Aabb2D aabb) => DisableCulling || _visibleAabb.Overlaps(aabb);

    public static void DrawQuad(float2 position, float2 size, float4 color) => DrawQuad(new float3(position, 0f), size, color);

    public static void DrawQuad(float3 position, float2 size, float4 color) => Draw(position, size, 0f, _whiteTexture, _uvMin, _uvOne, color);

    public static void DrawQuad(float2 position, float2 size, Texture2D texture, float tilingFactor = 1f, float4? tint = null) =>
        DrawQuad(new float3(position, 0f), size, texture, tilingFactor, tint);

    public static void DrawQuad(float3 position, float2 size, Texture2D texture, float tilingFactor = 1f, float4? tint = null) =>
        Draw(position, size, 0f, texture, _uvMin, new float2(tilingFactor, tilingFactor), tint ?? _white);

    public static void DrawQuad(float2 position, float2 size, SubTexture2D sub, float4? tint = null) =>
        DrawQuad(new float3(position, 0f), size, sub, tint);

    public static void DrawQuad(float3 position, float2 size, SubTexture2D sub, float4? tint = null) =>
        Draw(position, size, 0f, sub.Texture, sub.UvMin, sub.UvMax, tint ?? _white);

    public static void DrawRotatedQuad(float2 position, float2 size, float rotation, float4 color) =>
        DrawRotatedQuad(new float3(position, 0f), size, rotation, color);

    public static void DrawRotatedQuad(float3 position, float2 size, float rotation, float4 color) =>
        Draw(position, size, rotation, _whiteTexture, _uvMin, _uvOne, color);

    public static void DrawRotatedQuad(float2 position, float2 size, float rotation, Texture2D texture, float tilingFactor = 1f, float4? tint = null) =>
        DrawRotatedQuad(new float3(position, 0f), size, rotation, texture, tilingFactor, tint);

    public static void DrawRotatedQuad(float3 position, float2 size, float rotation, Texture2D texture, float tilingFactor = 1f, float4? tint = null) =>
        Draw(position, size, rotation, texture, _uvMin, new float2(tilingFactor, tilingFactor), tint ?? _white);

    public static void DrawRotatedQuad(float2 position, float2 size, float rotation, SubTexture2D sub, float4? tint = null) =>
        DrawRotatedQuad(new float3(position, 0f), size, rotation, sub, tint);

    public static void DrawRotatedQuad(float3 position, float2 size, float rotation, SubTexture2D sub, float4? tint = null) =>
        Draw(position, size, rotation, sub.Texture, sub.UvMin, sub.UvMax, tint ?? _white);

    private static void Draw(float3 position, float2 size, float rotation, Texture2D texture, float2 uvMin, float2 uvMax, float4 color)
    {
        if (texture.Destroyed)
            throw new InvalidOperationException("Tried to draw with a texture that was already freed");

        // View frustum culling
        if (!IsVisible(Aabb2D.ForQuad(new float2(position.X, position.Y), size, rotation)))
        {
            _culledQuads++;
            return;
        }

        // A batch can only use one texture, so a different one closes it and starts the next
        if (_batchTexture != null && _batchTexture != texture)
            Flush();

        if (_frameVertexCount + 4 > MAX_VERTICES)
        {
            if (!_overflowWarned)
            {
                Log.Core.Warn($"Renderer2D: more than {MAX_QUADS} quads in one frame, the rest are not drawn");
                _overflowWarned = true;
            }
            return;
        }

        _batchTexture = texture;

        var half = size * 0.5f;
        float2 c0, c1, c2, c3; // bottom left, bottom right, top right, top left
        if (rotation == 0f)
        {
            c0 = new float2(-half.X, -half.Y);
            c1 = new float2(half.X, -half.Y);
            c2 = new float2(half.X, half.Y);
            c3 = new float2(-half.X, half.Y);
        }
        else
        {
            var (sin, cos) = float.SinCos(rotation);
            float2 Rotate(float x, float y) => new(x * cos - y * sin, x * sin + y * cos);
            c0 = Rotate(-half.X, -half.Y);
            c1 = Rotate(half.X, -half.Y);
            c2 = Rotate(half.X, half.Y);
            c3 = Rotate(-half.X, half.Y);
        }

        var i = _frameVertexCount;
        _vertices[i + 0] = new QuadVertex { Position = new float3(position.X + c0.X, position.Y + c0.Y, position.Z), Color = color, TexCoord = new float2(uvMin.X, uvMax.Y) };
        _vertices[i + 1] = new QuadVertex { Position = new float3(position.X + c1.X, position.Y + c1.Y, position.Z), Color = color, TexCoord = new float2(uvMax.X, uvMax.Y) };
        _vertices[i + 2] = new QuadVertex { Position = new float3(position.X + c2.X, position.Y + c2.Y, position.Z), Color = color, TexCoord = new float2(uvMax.X, uvMin.Y) };
        _vertices[i + 3] = new QuadVertex { Position = new float3(position.X + c3.X, position.Y + c3.Y, position.Z), Color = color, TexCoord = new float2(uvMin.X, uvMin.Y) };

        _frameVertexCount += 4;
        _quadCount++;

        if (DisableBatching)
            Flush();
    }

    private static void Flush()
    {
        var vertexCount = _frameVertexCount - _batchStart;
        if (vertexCount == 0 || _batchTexture is null)
            return;

        // Drawing is only recorded here, and the GPU reads the vertices later when the frame is submitted.
        // So this batch must not overwrite an earlier one. Each batch is written after the previous one,
        // and the draw call adds the offset to its indices.
        _vertexBuffer.SetData<QuadVertex>(_vertices.AsSpan(_batchStart, vertexCount), _batchStart);

        var cb = Application.Instance.Renderer.CurrentCommandBuffer;
        _pipeline.Bind(cb);
        cb.PushConstants(_pipeline.Layout, VkShaderStageFlags.VertexBit, ByteSize.Zero, _viewProjection);
        Span<VkDescriptorSet> descriptorSets = [_batchTexture.DescriptorSet];
        cb.BindDescriptorSets(VkPipelineBindPoint.Graphics, _pipeline.Layout, 0, descriptorSets, []);
        _vertexBuffer.Bind(cb);
        _indexBuffer.Bind(cb);
        RenderCommand.DrawIndexed(_indexBuffer, vertexCount / 4 * 6, _batchStart);

        _drawCalls++;
        _batchStart = _frameVertexCount;
        _batchTexture = null;
    }
}




