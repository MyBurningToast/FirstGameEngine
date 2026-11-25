using Brutal.Numerics;
using Brutal.ShaderCApi;
using Brutal.VulkanApi;
using Engine;
using Engine.Renderer;

using var app = new Sandbox();
app.Run();

public class Sandbox : Application
{
    public Sandbox()
    {
        PushLayer(new ExampleLayer());
    }
}

public class ExampleLayer : Layer
{
    private Shader _shader = null!;
    private Pipeline _pipeline = null!;
    private VertexBuffer _vertexBuffer = null!;
    private IndexBuffer _indexBuffer = null!;

    public ExampleLayer() : base("Example") { }

    public override void OnAttach()
    {
        ReadOnlySpan<Vertex> vertices =
        [
            new(new float3(-0.5f, -0.5f, 0.0f), new float4(0.8f, 0.2f, 0.8f, 1.0f)),
            new(new float3(0.5f, -0.5f, 0.0f), new float4(0.2f, 0.3f, 0.8f, 1.0f)),
            new(new float3(0.0f, 0.5f, 0.0f), new float4(0.8f, 0.8f, 0.2f, 1.0f)),
        ];
        ReadOnlySpan<uint> indices = [0, 1, 2];

        _vertexBuffer = VertexBuffer.Create(vertices);
        _indexBuffer = IndexBuffer.Create(indices);
        const string FRAG_PATH = "assets/shaders/s.frag";
        const string VERT_PATH = "assets/shaders/s.vert";
        _shader = new Shader(File.ReadAllText(VERT_PATH), File.ReadAllText(FRAG_PATH));
        _pipeline = Pipeline.Create<Vertex>(_shader);
    }

    public override void OnDetach()
    {
        Application.Instance.Renderer.Device.WaitIdle();

        _pipeline.Dispose();
        _shader.Dispose();
        _indexBuffer.Dispose();
        _vertexBuffer.Dispose();
    }

    public override void OnUpdate()
    {
        if (Input.IsKeyPressed(KeyCode.Escape)) Environment.Exit(0);

        var cb = Application.Instance.Renderer.CurrentCommandBuffer;
        _pipeline.Bind(cb);
        _vertexBuffer.Bind(cb);
        _indexBuffer.Bind(cb);
        cb.DrawIndexed(_indexBuffer.Count, 1, 0, 0, 0);
    }
}

struct Vertex(float3 position, float4 color)
{
    public float3 Position = position;
    public float4 Color = color;
}
