using Brutal.ImGuiApi;
using Engine;
using Engine.Events;

public class InputTest : TestScene
{
    public override string Name => "Input: polling and events";

    public override string Description => "Nothing draws in this test. Events over an ImGui window are handled by ImGuiLayer and wont be logged";

    private const int MAX_LOG_LINES = 20;

    // every valid KeyCode value. excludes Unknown (-1) and removes duplicate key values
    private static readonly KeyCode[] _keys = Enum.GetValues<KeyCode>().Where(key => (int)key > 0).Distinct().ToArray();

    private readonly Queue<string> _log = new();
    private bool _logMouseMoved;

    public override void OnDetach() => _log.Clear();

    public override void OnEvent(Event e)
    {
        if (e is MouseMovedEvent && !_logMouseMoved)
            return;

        _log.Enqueue(e.ToString());
        while (_log.Count > MAX_LOG_LINES)
            _log.Dequeue();
    }

    public override void OnImGuiRender()
    {
        var mouse = Input.GetMousePosition();
        var held = string.Join(", ", _keys.Where(Input.IsKeyPressed));

        ImGui.Begin("Input"u8);

        ImGui.SeparatorText("Polling"u8);
        ImGui.Text($"Mouse: {mouse.X:F0}, {mouse.Y:F0}");
        ImGui.Text($"Left button: {Input.IsMouseButtonPressed(MouseCode.Left)}");
        ImGui.Text($"Right button: {Input.IsMouseButtonPressed(MouseCode.Right)}");
        ImGui.TextWrapped($"Keys held: {held}");

        ImGui.SeparatorText("Events, newest first"u8);
        ImGui.Checkbox("Log mouse moved"u8, ref _logMouseMoved);
        foreach (var line in _log.Reverse())
            ImGui.Text($"{line}");

        ImGui.End();
    }
}
