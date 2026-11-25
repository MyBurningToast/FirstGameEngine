using Brutal.Numerics;
using Brutal.VulkanApi;
using Engine;
using Engine.Events;
using Engine.Renderer;

using var app = new Sandbox();
app.Run();

public class Sandbox : Application
{
    public Sandbox()
    {
        PushLayer(new SandboxLayer());
    }
}

public class SandboxLayer : Layer
{
    private Shader _shader;
    private Pipeline _pipeline;
    private VertexBuffer _triangleVertexBuffer;
    private IndexBuffer _triangleIndexBuffer;

    private VertexBuffer _squareVertexBuffer;
    private IndexBuffer _squareIndexBuffer;

    private readonly OrthographicCameraController _cameraController;

    public SandboxLayer() : base("Sandbox")
    {
        var window = Application.Instance.Window;
        _cameraController = new OrthographicCameraController((float)window.Width / window.Height, rotation: true);
    }

    public override void OnAttach()
    {
        RenderCommand.SetClearColor(new float4(0.1f, 0.1f, 0.1f, 1f));

        ReadOnlySpan<Vertex> vertices =
        [
            new(new float3(-0.5f, -0.5f, 0.0f), new float4(0.8f, 0.2f, 0.8f, 1.0f)),
            new(new float3(0.5f, -0.5f, 0.0f), new float4(0.2f, 0.3f, 0.8f, 1.0f)),
            new(new float3(0.0f, 0.5f, 0.0f), new float4(0.8f, 0.8f, 0.2f, 1.0f)),
        ];
        ReadOnlySpan<uint> indices = [0, 1, 2];

        _triangleVertexBuffer = VertexBuffer.Create(vertices);
        _triangleIndexBuffer = IndexBuffer.Create(indices);

        var blue = new float4(0.2f, 0.3f, 0.8f, 1.0f);
        ReadOnlySpan<Vertex> squareVertices =
        [
            new(new float3(-0.5f, -0.5f, 0), blue),
            new(new float3(0.5f, -0.5f, 0), blue),
            new(new float3(0.5f, 0.5f, 0), blue),
            new(new float3(-0.5f, 0.5f, 0), blue),
        ];
        ReadOnlySpan<uint> squareIndices = [0, 1, 2, 2, 3, 0];

        _squareVertexBuffer = VertexBuffer.Create(squareVertices);
        _squareIndexBuffer = IndexBuffer.Create(squareIndices);
        _shader = Shader.CompileFile("assets/shaders/s.vert", "assets/shaders/s.frag");
        _pipeline = Pipeline.Create<Vertex>(_shader);
    }

    public override void OnDetach()
    {
        Application.Instance.Renderer.Device.WaitIdle();

        _pipeline.Dispose();
        _shader.Dispose();
        _squareIndexBuffer.Dispose();
        _squareVertexBuffer.Dispose();
        _triangleIndexBuffer.Dispose();
        _triangleVertexBuffer.Dispose();
    }

    public override void OnEvent(Event e) => _cameraController.OnEvent(e);

    public override void OnUpdate(Timestep ts)
    {
        if (Input.IsKeyPressed(KeyCode.Escape)) Application.Instance.Shutdown();

        _cameraController.OnUpdate(ts);

        Renderer.BeginScene(_cameraController.Camera);

        // a bunch of squares in a grid
        var scale = float4x4.CreateScale(0.1f);
        for (var y = 0; y < 20; y++)
        {
            for (var x = 0; x < 20; x++)
            {
                var transform = scale * float4x4.CreateTranslation(x * 0.11f, y * 0.11f, 0.0f);
                Renderer.Submit(_pipeline, _squareVertexBuffer, _squareIndexBuffer, transform);
            }
        }

        Renderer.Submit(_pipeline, _triangleVertexBuffer, _triangleIndexBuffer, float4x4.Identity);
        Renderer.EndScene();
    }
}

struct Vertex(float3 position, float4 color)
{
    public float3 Position = position;
    public float4 Color = color;
}