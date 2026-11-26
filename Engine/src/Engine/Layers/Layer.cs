using Engine.Events;

namespace Engine;

/// <summary>
/// Inherit from this and override what you need. Add it to the layerstack with <see cref="Application.PushLayer"/>
/// <para>Use <see cref="Application.PushOverlay"/> for things that should draw on top and get events first (like UI)</para>
/// <para>Pass a name for log output with <c>: base("Name")</c></para>
/// </summary>
public abstract class Layer(string name = "Layer")
{
    public string Name { get; } = name;

    /// <summary>Runs when pushed onto the stack, create resources here</summary>
    public virtual void OnAttach() { }
    /// <summary>Runs when popped or on shutdown, free resources here (the GPU is already idle)</summary>
    public virtual void OnDetach() { }
    /// <summary>Runs once per frame inside the render pass, bottom layer first</summary>
    public virtual void OnUpdate(Timestep ts) { }
    /// <summary>Runs per event, top layer first, set <c>e.Handled = true</c> to consume it</summary>
    public virtual void OnEvent(Event e) { }
    /// <summary>Draw ImGui windows here, runs after every layers OnUpdate</summary>
    public virtual void OnImGuiRender() { }
}