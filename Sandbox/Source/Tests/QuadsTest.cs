using Brutal.ImGuiApi;
using Brutal.Numerics;
using Engine;
using Engine.Events;
using Engine.Renderer;

public class QuadsTest : TestScene
{
    public override string Name => "Quads: batching and culling";

    public override string Description => "Draws a grid of quads";

    private const float CELL = 0.5f;

    private FreeCamera _camera = null!;
    private Texture2D _textureA = null!;
    private Texture2D _textureB = null!;

    private int _gridSize = 100;
    private bool _rotate;
    private bool _twoTextures;
    private int _switchEvery = 50;
    private float _time;

    public override void OnAttach()
    {
        _camera = new FreeCamera(8f);
        _textureA = TestTextures.Checkerboard("Quads A", 16, 4, (230, 230, 230), (90, 90, 90));
        _textureB = TestTextures.Checkerboard("Quads B", 16, 4, (230, 190, 90), (120, 70, 20));
    }

    public override void OnDetach()
    {
        Texture2D.Unload(_textureA);
        Texture2D.Unload(_textureB);
    }

    public override void OnEvent(Event e) => _camera.OnEvent(e);

    public override void OnUpdate(Timestep ts)
    {
        _camera.OnUpdate(ts);
        _time += ts;

        Renderer2D.BeginScene(_camera.Camera);

        var start = -_gridSize * CELL * 0.5f + CELL * 0.5f;
        var quadSize = new float2(CELL * 0.9f, CELL * 0.9f);
        var last = Math.Max(1, _gridSize - 1); // so a grid of 1 doesnt divide by 0
        var index = 0;

        for (var y = 0; y < _gridSize; y++)
        {
            for (var x = 0; x < _gridSize; x++)
            {
                var position = new float2(start + x * CELL, start + y * CELL);
                var color = new float4((float)x / last, 0.4f, (float)y / last, 1f);

                if (_rotate)
                {
                    var rotation = _time + index * 0.01f;
                    if (_twoTextures)
                        Renderer2D.DrawRotatedQuad(position, quadSize, rotation, TextureFor(index), tint: color);
                    else
                        Renderer2D.DrawRotatedQuad(position, quadSize, rotation, color);
                }
                else
                {
                    if (_twoTextures)
                        Renderer2D.DrawQuad(position, quadSize, TextureFor(index), tint: color);
                    else
                        Renderer2D.DrawQuad(position, quadSize, color);
                }
                index++;
            }
        }

        Renderer2D.EndScene();
    }

    // switches texture every 2 quads
    private Texture2D TextureFor(int index) => (index / _switchEvery) % 2 == 0 ? _textureA : _textureB;

    public override void OnImGuiRender()
    {
        ImGui.Begin("Quads"u8);

        ImGui.SliderInt("Grid size"u8, ref _gridSize, 1, 140);
        ImGui.Text($"Quads submitted: {_gridSize * _gridSize}");

        ImGui.Checkbox("Rotate"u8, ref _rotate);
        ImGui.Checkbox("Two textures"u8, ref _twoTextures);
        if (_twoTextures)
            ImGui.SliderInt("Switch texture every"u8, ref _switchEvery, 1, 1000);

        ImGui.Text($"Zoom: {_camera.ZoomLevel:F2}");
        ImGui.End();
    }
}

