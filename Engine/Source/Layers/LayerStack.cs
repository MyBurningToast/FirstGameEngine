using Brutal.VulkanApi;

namespace ToastEngine;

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

        Detach(layer);
        _layers.RemoveAt(i);
        _layerInsert--;
    }

    public void PopOverlay(Layer overlay)
    {
        var i = _layers.IndexOf(overlay);
        if (i < _layerInsert)
            throw new InvalidOperationException($"{overlay.Name} is not an overlay in the stack");

        Detach(overlay);
        _layers.RemoveAt(i);
    }

    public void Clear()
    {
        for (var i = _layers.Count - 1; i >= 0; i--)
        {
            Detach(_layers[i]);
        }
        _layers.Clear();
        _layerInsert = 0;
    }

    // gpu may still be using the layers resources, so wait before it frees them
    private static void Detach(Layer layer)
    {
        Application.Instance.Renderer.Device.WaitIdle();
        layer.OnDetach();
        Log.Core.Info($"Layer '{layer.Name}' detached");
    }
}
