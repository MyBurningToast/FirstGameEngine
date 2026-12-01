using Brutal.ImGuiApi;
using Brutal.Numerics;
using Engine;
using Engine.Events;
using Engine.Renderer;

public class TestRunner : Layer
{
    private readonly TestScene[] _tests;
    private int _active = -1;
    private int _requested; // switch at the start of next frame

    public TestRunner(params TestScene[] tests) : base("TestRunner")
    {
        _tests = tests;
    }

    public override void OnAttach()
    {
        RenderCommand.SetClearColor(new float4(0.12f, 0.12f, 0.14f, 1f));
    }

    public override void OnDetach()
    {
        if (_active >= 0)
            _tests[_active].OnDetach();
    }

    public override void OnEvent(Event e)
    {
        var dispatcher = new EventDispatcher(e);
        dispatcher.Dispatch<KeyPressedEvent>(OnKeyPressed);

        if (_active >= 0)
            _tests[_active].OnEvent(e);
    }

    private bool OnKeyPressed(KeyPressedEvent e)
    {
        var index = e.KeyCode - (int)KeyCode.F1; // the function keys have consecutive codes
        if (index >= 0 && index < _tests.Length)
            _requested = index;

        return false;
    }

    public override void OnUpdate(Timestep ts)
    {
        if (Input.IsKeyPressed(KeyCode.Escape))
            Application.Instance.Shutdown();

        if (_requested != _active)
        {
            if (_active >= 0)
                _tests[_active].OnDetach();

            _active = _requested;
            _tests[_active].OnAttach();
        }

        Renderer2D.ResetStats();
        _tests[_active].OnUpdate(ts);
    }

    public override void OnImGuiRender()
    {
        ImGui.SetNextWindowPos(new float2(10f, 10f), ImGuiCond.FirstUseEver);
        ImGui.Begin("Sandbox"u8);

        ImGui.Text($"Frame time: {Time.SmoothDeltaTime * 1000f:F2} ms ({Time.SmoothFramesPerSecond:F0} FPS)");
        ImGui.Separator();

        for (var i = 0; i < _tests.Length; i++)
        {
            if (ImGui.Selectable($"F{i + 1}  {_tests[i].Name}", i == _requested))
                _requested = i;
        }

        if (_active >= 0)
        {
            ImGui.Separator();
            ImGui.TextWrapped($"{_tests[_active].Description}");
        }

        ImGui.Separator();
        var batching = Renderer2D.DisableBatching;
        if (ImGui.Checkbox("Disable batching"u8, ref batching))
            Renderer2D.DisableBatching = batching;

        var culling = Renderer2D.DisableCulling;
        if (ImGui.Checkbox("Disable culling"u8, ref culling))
            Renderer2D.DisableCulling = culling;

        var stats = Renderer2D.Stats;
        ImGui.Text($"Draw calls: {stats.DrawCalls}");
        ImGui.Text($"Quads drawn: {stats.QuadCount}");
        ImGui.Text($"Quads culled: {stats.CulledQuads}");
        ImGui.Text("F1-F4 switch test, Esc quits"u8);
        ImGui.End();

        if (_active >= 0)
        {
            ImGui.SetNextWindowPos(new float2(10f, 350f), ImGuiCond.FirstUseEver);
            _tests[_active].OnImGuiRender();
        }
    }
}



