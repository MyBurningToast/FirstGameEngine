using Brutal.Numerics;

namespace ToastEngine;

/// <summary>Settings for the startup splash screen</summary>
public sealed record SplashProps
{
    public float4 BackgroundColor { get; init; } = new(0.94f, 0.94f, 0.92f, 1f);
    /// <summary>When true, the splash screen uses the white logo instead of the black one</summary>
    public bool UseWhiteLogo { get; init; } = false;
    public float FadeInSeconds { get; init; } = 0.75f;
    public float HoldSeconds { get; init; } = 2f;
    public float FadeOutSeconds { get; init; } = 0.75f;
}

internal sealed class SplashScreen
{
    public const float MIN_HOLD_SECONDS = 1f;
    private const string BLACK_LOGO_RESOURCE = "Assets/LOGO_BRUTAL_BLK.png";
    private const string WHITE_LOGO_RESOURCE = "Assets/LOGO_BRUTAL_WHT.png";
    private const float MAX_STEP_SECONDS = 0.1f; // loading the logo adds a bit of time to the first frame, so cap it
    private const float WIDTH_FRACTION = 0.8f; // the logo takes at most 80% of the window width
    private const float HEIGHT_FRACTION = 0.7f; // and at most 70% of its height

    public bool IsActive { get; private set; }

    private readonly SplashProps _props;
    private readonly float _fadeIn;
    private readonly float _hold;
    private readonly float _fadeOut;

    private readonly OrthographicCamera _camera = new(-1f, 1f, -1f, 1f);
    private Texture2D? _logo;
    private float4 _previousClearColor;
    private float _elapsed;

    private const bool SKIP_SPLASH_SCREEN_IN_DEBUG_BUILDS = true;

    public SplashScreen(SplashProps? props)
    {
        _props = props ?? new SplashProps();
        _fadeIn = MathF.Max(0f, _props.FadeInSeconds);
        _hold = MathF.Max(MIN_HOLD_SECONDS, _props.HoldSeconds);
        _fadeOut = MathF.Max(0f, _props.FadeOutSeconds);

#if DEBUG
        if (SKIP_SPLASH_SCREEN_IN_DEBUG_BUILDS)
        {
            _fadeIn = 0f;
            _hold = 0f;
            _fadeOut = 0f;
        }
#endif
    }

    public void Begin()
    {
        var logo = _props.UseWhiteLogo ? WHITE_LOGO_RESOURCE : BLACK_LOGO_RESOURCE;
        using var stream = typeof(SplashScreen).Assembly.GetManifestResourceStream(logo) ?? throw new InvalidOperationException($"The BRUTAL logo was not found at: {logo}");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        _logo = Texture2D.LoadFromMemory(memory.ToArray(), "BRUTAL splash screen logo");

        var renderer = Application.Instance.Renderer;
        _previousClearColor = renderer.ClearColor;
        renderer.ClearColor = _props.BackgroundColor;

        _elapsed = 0f;
        IsActive = true;
        Log.Core.Info("Splash screen started");
    }

    public void OnUpdate(Timestep ts)
    {
        if (!IsActive)
            return;

        _elapsed += MathF.Min(ts, MAX_STEP_SECONDS);

        if (_elapsed >= _fadeIn + _hold + _fadeOut)
        {
            End();
            return;
        }

        DrawLogo(Alpha());
    }

    private float Alpha()
    {
        float t;
        if (_elapsed < _fadeIn)
            t = _elapsed / _fadeIn;
        else if (_elapsed < _fadeIn + _hold)
            t = 1f;
        else
            t = 1f - (_elapsed - _fadeIn - _hold) / _fadeOut;

        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t); // smoothstep
    }

    private void DrawLogo(float alpha)
    {
        var window = Application.Instance.Window;
        if (window.Width == 0 || window.Height == 0 || _logo is null)
            return;

        // the view is 2 units tall and as wide as the window's aspect ratio makes it
        var aspect = (float)window.Width / window.Height;
        _camera.SetProjection(-aspect, aspect, -1f, 1f);

        // uniform scale only
        var scale = MathF.Min(2f * aspect * WIDTH_FRACTION / _logo.Width, 2f * HEIGHT_FRACTION / _logo.Height);
        var size = new float2(_logo.Width * scale, _logo.Height * scale);

        Renderer2D.BeginScene(_camera);
        Renderer2D.DrawQuad(new float2(0f, 0f), size, _logo, 1f, new float4(1f, 1f, 1f, alpha));
        Renderer2D.EndScene();
    }

    private void End()
    {
        IsActive = false;
        Application.Instance.Renderer.ClearColor = _previousClearColor;

        if (_logo is not null)
        {
            Texture2D.Unload(_logo);
            _logo = null;
        }

        Log.Core.Info("Splash screen finished");
    }
}
