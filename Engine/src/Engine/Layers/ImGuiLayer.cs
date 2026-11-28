using Brutal.ImGuiApi;
using Brutal.ImGuiApi.Backends;
using Brutal.VulkanApi;

namespace Engine;

public sealed class ImGuiLayer : Layer
{
    private ImGuiContextPtr _context;
    private GlfwBackend? _platformBackend;
    private VulkanBackend? _rendererBackend;

    public ImGuiLayer() : base("ImGuiLayer") { }

    public override void OnAttach()
    {
        var app = Application.Instance;
        var vk = app.Renderer;

        _context = ImGui.CreateContext();
        //ImGui.GetIO().IniFilename = null;

        _platformBackend = new GlfwBackend(app.Window.Native, GlfwBackend.ClientApi.Vulkan);
        _rendererBackend = new VulkanBackend(new VulkanBackend.CreateInfo
        {
            Device = vk.Device,
            GraphicsQueue = vk.GraphicsQueue,
            RenderPass = vk.RenderPass,
            MinImageCount = vk.MinImageCount,
            ImageCount = vk.ImageCount,
            SampleCount = VkSampleCountFlags._1Bit,
            DescriptorPoolSize = 64,
        });
    }

    public override void OnDetach()
    {
        _rendererBackend?.Dispose();
        _platformBackend?.Dispose();
        _rendererBackend = null;
        _platformBackend = null;

        ImGui.DestroyContext(_context);
    }

    public override void OnUpdate(Timestep ts)
    {
        _platformBackend!.NewFrame();
        _rendererBackend!.NewFrame();
        ImGui.NewFrame();
        ImString.SharedStorage.Reset(); // recycle scratch memory used by $"..." ImGui strings

        foreach (var layer in Application.Instance.Layers)
            layer.OnImGuiRender();

        //ImGui.ShowDemoWindow();

        ImGui.Render();
        _rendererBackend.RenderDrawData(ImGui.GetDrawData(), Application.Instance.Renderer.CurrentCommandBuffer);
    }
}