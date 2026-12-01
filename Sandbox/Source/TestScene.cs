using Engine;
using Engine.Events;

public abstract class TestScene
{
    public abstract string Name { get; }
    public virtual string Description => "";

    /// <summary>Create textures and other GPU resources here. Only the selected test is attached</summary>
    public virtual void OnAttach() { }

    /// <summary>Free everything OnAttach created</summary>
    public virtual void OnDetach() { }

    public virtual void OnUpdate(Timestep ts) { }
    public virtual void OnEvent(Event e) { }

    /// <summary>Draw one ImGui window with the settings of the test</summary>
    public virtual void OnImGuiRender() { }
}
