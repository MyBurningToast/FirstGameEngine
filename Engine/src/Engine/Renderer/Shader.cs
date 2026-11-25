using System.Text;
using Brutal.ShaderCApi;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace Engine.Renderer;

public sealed unsafe class Shader : IDisposable
{
    public ShaderStages Stages { get; }

    public Shader(string vertexSource, string fragmentSource)
    {
        var device = Application.Instance.Renderer.Device;

        using var compiler = ShaderC.CreateCompiler();
        using var options = ShaderC.CreateCompilerOptions();
#if DEBUG
        options.SetOptimizationLevel(OptimizationLevel.Zero);
        options.SetGenerateDebugInfo();
#else
        options.SetOptimizationLevel(OptimizationLevel.Performance);
#endif

        VkShaderModule Compile(string source, ShaderKind kind, bool asFile = false)
        {
            using var spirv = compiler.Compile(Encoding.UTF8.GetBytes(source), kind, "shader"u8, "main"u8, options);
            return ShaderModuleExtensions.FromSpirv(device, new ReadOnlySpan<byte>(spirv.GetBytes(), (int)spirv.GetLength()), null);
        }

        Stages = new ShaderStages(
            device,
            [
                Presets.ShaderStage.Vertex(Compile(vertexSource, ShaderKind.VertexShader)),
                Presets.ShaderStage.Fragment(Compile(fragmentSource, ShaderKind.FragmentShader)),
            ],
            null
        );
        Log.Core.Info($"Shader compiled");
    }

    public void Dispose()
    {
        Stages.Dispose();
        Log.Core.Trace("Shader destroyed");
    }
}
