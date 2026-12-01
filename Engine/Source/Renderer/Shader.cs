using Brutal.ShaderCApi;
using Brutal.Strings;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;

namespace Engine.Renderer;

public sealed unsafe class Shader : IDisposable
{
    public ShaderStages Stages { get; }

    public static Shader Compile(ReadOnlySpan<byte> vertexSource, ReadOnlySpan<byte> fragmentSource, string vertexName = "vertex", string fragmentName = "fragment")
    {
        using var compiler = ShaderC.CreateCompiler();
        using var options = CreateOptions();

        using var vertex = compiler.Compile(vertexSource, ShaderKind.VertexShader, new String8(vertexName), "main"u8, options);
        using var fragment = compiler.Compile(fragmentSource, ShaderKind.FragmentShader, new String8(fragmentName), "main"u8, options);

        var shader = new Shader(vertex, fragment);
        Log.Core.Trace($"Shader compiled ({vertexName}, {fragmentName})");
        return shader;
    }

    public static Shader CompileFile(string vertexPath, string fragmentPath) => Compile(File.ReadAllBytes(vertexPath), File.ReadAllBytes(fragmentPath), vertexPath, fragmentPath);

    // Compiles shaders built into the engine DLL
    internal static Shader CompileEmbedded(string vertexName, string fragmentName) => 
        Compile(LoadEmbedded(vertexName), LoadEmbedded(fragmentName), vertexName, fragmentName);

    private static byte[] LoadEmbedded(string name)
    {
        using var stream =
            typeof(Shader).Assembly.GetManifestResourceStream($"Shaders/{name}")
            ?? throw new FileNotFoundException($"Embedded shader '{name}' not found");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    private Shader(CompilationResult vertex, CompilationResult fragment)
    {
        var device = Application.Instance.Renderer.Device;

        Stages = new ShaderStages(
            device,
            [
                Presets.ShaderStage.Vertex(CreateModule(device, vertex)),
                Presets.ShaderStage.Fragment(CreateModule(device, fragment)),
            ],
            null
        );
    }

    private static VkShaderModule CreateModule(DeviceEx device, CompilationResult spirv) =>
        ShaderModuleExtensions.FromSpirv(device, new ReadOnlySpan<byte>(spirv.GetBytes(), (int)spirv.GetLength()), null);

    private static CompileOptions CreateOptions()
    {
        var options = ShaderC.CreateCompilerOptions();
#if DEBUG
        options.SetOptimizationLevel(OptimizationLevel.Zero);
        options.SetGenerateDebugInfo();
#else
        options.SetOptimizationLevel(OptimizationLevel.Performance);
#endif
        return options;
    }

    public void Dispose()
    {
        Stages.Dispose();
        Log.Core.Trace("Shader destroyed");
    }
}