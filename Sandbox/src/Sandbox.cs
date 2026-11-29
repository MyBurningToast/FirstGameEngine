using Brutal.ImGuiApi;
using Brutal.Numerics;
using Engine;
using Engine.Events;
using Engine.Renderer;

public class Sandbox : Application
{
    const bool VSYNC = false;
    public Sandbox() : base(VSYNC)
    {
        PushLayer(new SandboxLayer());
    }
}

public class SandboxLayer : Layer
{
    private readonly CameraController _cameraController;
    private Texture2D _checkerboardTexture;
    private float _rotation;
    private Texture2D _playerTexture;
    private float2 _playerPos;

    private const float PIXELS_PER_UNIT = 16f;
    private static float2 SpriteSize(Texture2D tex) => new float2(tex.Width, tex.Height) / PIXELS_PER_UNIT;

    public SandboxLayer() : base("Sandbox")
    {
        var window = Application.Instance.Window;
        _cameraController = new CameraController((float)window.Width / window.Height);
    }

    public override void OnAttach()
    {
        RenderCommand.SetClearColor(new float4(0.1f, 0.1f, 0.1f, 1f));
        _checkerboardTexture = Texture2D.Load("assets/textures/checkerboard.png");

        _playerTexture = Texture2D.Load("assets/textures/player.png");

    }

    public override void OnDetach()
    {
        _checkerboardTexture.Dispose();
        _playerTexture.Dispose();
    }

    public override void OnEvent(Event e) => _cameraController.OnEvent(e);

    public override void OnUpdate(Timestep ts)
    {
        if (Input.IsKeyPressed(KeyCode.Escape)) Application.Instance.Shutdown();

        _cameraController.OnUpdate(ts);
        _rotation += ts;

        Renderer2D.ResetStats();
        Renderer2D.BeginScene(_cameraController.Camera);

        //Renderer2D.DrawQuad(new float2(0f, 0f), new float2(10f, 10f), _checkerboardTexture, tilingFactor: 10f);

        var gridSize = 140; // side length
        var cellSize = 0.5f;
        var padding = 0.05f;
        var quadSize = new float2(cellSize - padding, cellSize - padding);

        // Center the grid
        var halfExtent = (gridSize * cellSize) / 2f;
        var startOffset = -halfExtent + (cellSize / 2f);

        for (var y = 0; y < gridSize; y++) // grid of quads
        {
            for (var x = 0; x < gridSize; x++)
            {
                var posX = startOffset + (x * cellSize);
                var posY = startOffset + (y * cellSize);

                // Normalize x and y from [0, gridSize - 1] to [0.0, 1.0] for the color gradient
                var u = (float)x / (gridSize - 1);
                var v = (float)y / (gridSize - 1);
                var color = new float4(u, 0.4f, v, 1f);

                Renderer2D.DrawQuad(new float2(posX, posY), quadSize, color);
            }
        }


        //Renderer2D.DrawRotatedQuad(new float2(1f, 0f), new float2(0.8f, 0.8f), -float.DegreesToRadians(45f) + _rotation, new float4(0.8f, 0.2f, 0.3f, 1f));
        //Renderer2D.DrawQuad(new float2(-1f, 0f), new float2(0.8f, 0.8f), new float4(0.2f, 0.3f, 0.8f, 1f));

        Renderer2D.DrawQuad(new float3(_playerPos, 0.1f), SpriteSize(_playerTexture), _playerTexture);

        Renderer2D.EndScene();
    }

    public override void OnImGuiRender()
    { 
        var stats = Renderer2D.Stats;

        ImGui.Begin("Renderer2D Stats"u8);

        //ImGui.Text($"Frame time: {Time.SmoothDeltaTime * 1000f:F2} ms (raw: {Time.DeltaTime * 1000f:F2})");
        //ImGui.Text($"FPS: {Time.SmoothFramesPerSecond:F0} (raw: {Time.FramesPerSecond:F0})");
        ImGui.Text($"Frame time: {Time.SmoothDeltaTime * 1000f:F2} ms");
        ImGui.Text($"FPS: {Time.SmoothFramesPerSecond:F0}");

        var batching = Renderer2D.DisableBatching;
        if (ImGui.Checkbox("Disable batching"u8, ref batching))
            Renderer2D.DisableBatching = batching;

        var culling = Renderer2D.DisableCulling;
        if (ImGui.Checkbox("Disable culling"u8, ref culling))
            Renderer2D.DisableCulling = culling;

        ImGui.Text($"Draw calls: {stats.DrawCalls}");
        ImGui.Text($"Quads: {stats.QuadCount}");
        ImGui.Text($"Vertices: {stats.VertexCount}");
        ImGui.Text($"Indices: {stats.IndexCount}");
        ImGui.End();

        var cameraInfo = _cameraController.Info;

        ImGui.Begin("Camera Info"u8);

        ImGui.Text($"Position: ({cameraInfo.Position.X:F2}, {cameraInfo.Position.Y:F2})");
        ImGui.Text($"Rotation: {cameraInfo.Rotation:F1}°");
        ImGui.Text($"Zoom level: {cameraInfo.ZoomLevel:F2}");
        ImGui.Text($"Aspect ratio: {cameraInfo.AspectRatio:F2}");

        ImGui.Separator();

        ImGui.Text($"Min zoom: {cameraInfo.MinZoom:F2}");
        ImGui.Text($"Zoom step: {cameraInfo.ZoomStep:F2}");
        ImGui.Text($"Rotation speed: {cameraInfo.RotationSpeed:F1}");
        ImGui.Text($"Translation speed: {cameraInfo.TranslationSpeed:F1}");

        ImGui.End();
    }
}
