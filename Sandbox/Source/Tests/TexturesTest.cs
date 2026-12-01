using Brutal.ImGuiApi;
using Brutal.Numerics;
using Engine;
using Engine.Events;
using Engine.Renderer;

/// <summary>Tiling, tint, transparency and sprite sheets</summary>
public class TexturesTest : TestScene
{
    public override string Name => "Textures: tiling, blending, sprite sheet";

    public override string Description =>
        "1) A tiled checkerboard\n2)Two fading discs over a red square\n3)Sections of a single sprite sheet with a letter F on each";

    private const int CELL_SIZE = 16;
    private const int COLS = 3;
    private const int ROWS = 3;

    private FreeCamera _camera = null!;
    private Texture2D _checker = null!;
    private Texture2D _blob = null!;
    private Texture2D _sheet = null!;
    private SubTexture2D[] _cells = null!;

    private float _tiling = 4f;
    private float4 _tint = new(1f, 1f, 1f, 1f);
    private int _framesPerSecond = 6;
    private float _time;

    public override void OnAttach()
    {
        _camera = new FreeCamera(4f, new float2(2.5f, 0.5f));

        _checker = TestTextures.Checkerboard("Textures checker", 64, 8, (230, 230, 230), (60, 60, 60));
        _blob = TestTextures.SoftBlob("Textures blob", 32);
        _sheet = TestTextures.SpriteSheet("Textures sheet", COLS, ROWS, CELL_SIZE);

        _cells = new SubTexture2D[COLS * ROWS];
        for (var i = 0; i < _cells.Length; i++)
            _cells[i] = SubTexture2D.FromGrid(_sheet, i % COLS, i / COLS, CELL_SIZE, CELL_SIZE);
    }

    public override void OnDetach()
    {
        Texture2D.Unload(_checker);
        Texture2D.Unload(_blob);
        Texture2D.Unload(_sheet);
    }

    public override void OnEvent(Event e) => _camera.OnEvent(e);

    public override void OnUpdate(Timestep ts)
    {
        _camera.OnUpdate(ts);
        _time += ts;

        Renderer2D.BeginScene(_camera.Camera);

        // tiling and tint
        Renderer2D.DrawQuad(new float2(-1f, 2f), new float2(2f, 2f), _checker, _tiling, _tint);

        // transparency: two discs over a red quad, the red has to show through and the discs through each other
        Renderer2D.DrawQuad(new float2(2f, 2f), new float2(2f, 2f), new float4(0.8f, 0.2f, 0.2f, 1f));
        Renderer2D.DrawQuad(new float2(1.7f, 2f), new float2(1.6f, 1.6f), _blob, 1f, new float4(0.2f, 0.6f, 1f, 1f));
        Renderer2D.DrawQuad(new float2(2.3f, 2f), new float2(1.6f, 1.6f), _blob, 1f, new float4(1f, 1f, 0.2f, 1f));

        // the whole sheet
        Renderer2D.DrawQuad(new float2(-1f, -0.5f), new float2(2f, 2f), _sheet);

        // each cell by itself, laid out like the sheet but wiht some spacing
        for (var i = 0; i < _cells.Length; i++)
        {
            var position = new float2(1.5f + (i % COLS) * 1f, 0.5f - (i / COLS) * 1f);
            Renderer2D.DrawQuad(position, new float2(0.9f, 0.9f), _cells[i]);
        }

        // animates through the cell sheet and rotate at same time
        var frame = (int)(_time * _framesPerSecond) % _cells.Length;
        Renderer2D.DrawRotatedQuad(new float2(5.5f, -0.5f), new float2(2f, 2f), _time, _cells[frame]);

        Renderer2D.EndScene();
    }

    public override void OnImGuiRender()
    {
        ImGui.Begin("Textures"u8);
        ImGui.SliderFloat("Tiling"u8, ref _tiling, 0.5f, 16f);
        ImGui.ColorEdit4("Tint"u8, ref _tint);
        ImGui.SliderInt("Animation FPS"u8, ref _framesPerSecond, 1, 30);
        ImGui.End();
    }
}