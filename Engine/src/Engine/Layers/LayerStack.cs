namespace Engine;

public class LayerStack
{
    private readonly List<Layer> _layers = [];
    private int _layerInsert; // layers go before this index, overlays after

    public IReadOnlyList<Layer> Layers => _layers;

    public void PushLayer(Layer layer)
    {
        _layers.Insert(_layerInsert++, layer);
        layer.OnAttach();
        Log.Core.Info($"Layer '{layer.Name}' attached");
    }

    public void PushOverlay(Layer overlay)
    {
        _layers.Add(overlay);
        overlay.OnAttach();
        Log.Core.Info($"Layer '{overlay.Name}' attached");
    }

    public void PopLayer(Layer layer)
    {
        var i = _layers.IndexOf(layer);
        if (i < 0 || i >= _layerInsert)
            throw new InvalidOperationException($"{layer.Name} is not a layer in the stack");

        layer.OnDetach();
        _layers.RemoveAt(i);
        _layerInsert--;
        Log.Core.Info($"Layer '{layer.Name}' detached");
    }

    public void PopOverlay(Layer overlay)
    {
        var i = _layers.IndexOf(overlay);
        if (i < _layerInsert)
            throw new InvalidOperationException($"{overlay.Name} is not an overlay in the stack");

        overlay.OnDetach();
        _layers.RemoveAt(i);
        Log.Core.Info($"Layer '{overlay.Name}' detached");
    }

    public void Clear()
    {
        for (var i = _layers.Count - 1; i >= 0; i--)
        {
            _layers[i].OnDetach();
            Log.Core.Info($"Layer '{_layers[i].Name}' detached");
        }
        _layers.Clear();
        _layerInsert = 0;
    }
}
