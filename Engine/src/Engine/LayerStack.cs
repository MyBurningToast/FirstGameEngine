namespace Engine;

public class LayerStack
{
    private readonly List<Layer> _layers = [];
    private int _layerInsert; // layers go before this index, overlays after

    public IReadOnlyList<Layer> Layers => _layers;
    public void PushLayer(Layer layer) => _layers.Insert(_layerInsert++, layer);
    public void PushOverlay(Layer overlay) => _layers.Add(overlay);
    public void PopLayer(Layer layer)
    {
        var i = _layers.IndexOf(layer);
        if (i < 0 || i >= _layerInsert)
            throw new InvalidOperationException($"{layer.Name} is not a layer in the stack");

        _layers.RemoveAt(i);
        _layerInsert--;
    }
    public void PaperOverlay(Layer overlay)
    {
        var i = _layers.IndexOf(overlay);
        if (i < _layerInsert)
            throw new InvalidOperationException($"{overlay.Name} is not an overlay in the stack");
        _layers.RemoveAt(i);
    }
}
