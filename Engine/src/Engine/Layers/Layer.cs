using Engine.Events;

namespace Engine;

public abstract class Layer(string name = "Layer")
{
    public string Name { get; } = name;

    public virtual void OnAttach() { }
    public virtual void OnDetach() { }
    public virtual void OnUpdate(Timestep ts) { }
    public virtual void OnEvent(Event e) { }
}