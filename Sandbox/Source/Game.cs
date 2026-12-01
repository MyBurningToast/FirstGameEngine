using Brutal.ImGuiApi;
using Brutal.Numerics;
using Brutal.VulkanApi;
using Engine;
using Engine.Events;
using Engine.Renderer;

public class Game : Layer
{
    private readonly CameraController _cameraController;
    private readonly Player _player;
    private readonly RemotePlayers _remotePlayers;
    private readonly LaunchOptions _options;

    private Texture2D _checkerboardTexture;
    private Texture2D _playerTexture;
    private Texture2D _playerSheet;
    private SubTexture2D[] _playerFacingSprites;

    public enum Facing
    {
        East = 0,
        NorthEast = 1,
        North = 2,
        NorthWest = 3,
        West = 4,
        SouthWest = 5,
        South = 6,
        SouthEast = 7,
        Forward = 8,
    }

    private const float PIXELS_PER_UNIT = 16f;
    private static readonly float4 _remoteTint = new(1f, 0.6f, 0.6f, 1f);
    private static float2 SpriteSize(Texture2D tex) => new float2(tex.Width, tex.Height) / PIXELS_PER_UNIT;

    public Game(LaunchOptions options) : base("Sandbox")
    {
        _options = options;
        var window = Application.Instance.Window;
        _cameraController = new CameraController((float)window.Width / window.Height);
        _player = new();
        _remotePlayers = new(Application.Instance.Network);
    }

    public override void OnAttach()
    {
        RenderCommand.SetClearColor(new float4(0.1f, 0.1f, 0.1f, 1f));

        _checkerboardTexture = Texture2D.Load("assets/textures/checkerboard.png");
        _playerTexture = Texture2D.Load("assets/textures/player.png");
        _playerSheet = Texture2D.Load("assets/textures/player_sheet.png");
        _playerFacingSprites =
        [
            SubTexture2D.FromGrid(_playerSheet, 2, 1, 16, 16), // East
            SubTexture2D.FromGrid(_playerSheet, 2, 0, 16, 16), // NorthEast
            SubTexture2D.FromGrid(_playerSheet, 1, 0, 16, 16), // North
            SubTexture2D.FromGrid(_playerSheet, 0, 0, 16, 16), // NorthWest
            SubTexture2D.FromGrid(_playerSheet, 0, 1, 16, 16), // West
            SubTexture2D.FromGrid(_playerSheet, 0, 2, 16, 16), // SouthWest
            SubTexture2D.FromGrid(_playerSheet, 1, 2, 16, 16), // South
            SubTexture2D.FromGrid(_playerSheet, 2, 2, 16, 16), // SouthEast
            SubTexture2D.FromGrid(_playerSheet, 1, 1, 16, 16), // Forward
        ];
        var net = Application.Instance.Network;
        switch (_options.Mode)
        {
            case NetMode.Host: net.StartHost(_options.Port); break;
            case NetMode.Join: net.StartClient(_options.Address, _options.Port); break;
        }
    }

    public override void OnEvent(Event e)
    {
        _cameraController.OnEvent(e);
    }

    public override void OnUpdate(Timestep ts)
    {
        if (Input.IsKeyPressed(KeyCode.Escape)) Application.Instance.Shutdown();

        _player.OnUpdate(ts);
        _remotePlayers.OnUpdate(ts, _player.Position);
        _cameraController.OnUpdate(ts, _player.Position);

        Renderer2D.ResetStats();
        Renderer2D.BeginScene(_cameraController.Camera);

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

        //foreach (var remote in _remotePlayers.All)
        //Renderer2D.DrawQuad(new float3(remote.Shown, 0.1f), SpriteSize(_playerTexture), _playerTexture, tint: _remoteTint);

        //Renderer2D.DrawQuad(new float3(_player.Position, 0.1f), SpriteSize(_playerTexture), _playerTexture);

        Renderer2D.DrawQuad(_player.Position, float2.One, _playerFacingSprites[(int)CurrentPlayerSprite()]);

        Renderer2D.EndScene();
    }

    private Facing CurrentPlayerSprite()
    {
        var mouseWorldPos = _cameraController.Camera.ScreenToWorld(Input.GetMousePosition());
        var toMouse = mouseWorldPos - _player.Position;

        const float PLAYER_SIZE = 1f;
        if (toMouse.LengthSquared() < PLAYER_SIZE * PLAYER_SIZE)
            return Facing.Forward;

        const int directionCount = 8;
        const float sectorAngle = MathF.Tau / directionCount;

        var angle = MathF.Atan2(toMouse.Y, toMouse.X);
        var shiftedAngle = (angle + (sectorAngle / 2f) + MathF.Tau) % MathF.Tau;

        var currentSector = (int)(shiftedAngle / sectorAngle);
        return (Facing)currentSector;
    }

    public override void OnImGuiRender()
    {
        var stats = Renderer2D.Stats;

        ImGui.Begin("Renderer2D Stats"u8);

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

        ImGui.Begin("Player"u8);
        ImGui.Text($"Position: {_player.Position.X:F2}, {_player.Position.Y:F2}");
        ImGui.End();

        var net = Application.Instance.Network;
        ImGui.Begin("Network"u8);
        ImGui.Text($"Mode: {_options.Mode}");
        ImGui.Text($"Connected: {net.IsConnected}");
        ImGui.Text($"Remote players: {_remotePlayers.Count}");
        ImGui.End();
    }
}

