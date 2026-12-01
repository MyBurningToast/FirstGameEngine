namespace ToastEngine;

/// <summary>Frame timing. Application updates this once per drawn frame</summary>
public static class Time
{
    /// <summary>Last frame's duration in seconds</summary>
    public static float DeltaTime { get; private set; }

    /// <summary>Seconds since the first frame</summary>
    public static double TotalTime { get; private set; }

    public static long FrameCount { get; private set; }

    public static float FramesPerSecond => DeltaTime > 0f ? 1f / DeltaTime : 0f;

    private const float FPS_UPDATE_INTERVAL_SECONDS = 0.25f;
    public static float SmoothFramesPerSecond { get; private set; }
    public static float SmoothDeltaTime { get; private set; }


    private static float _accumulatedTime;
    private static int _accumulatedFrames;

    internal static void Update(float deltaTime)
    {
        FrameCount++;
        DeltaTime = deltaTime;
        TotalTime += deltaTime;

        _accumulatedTime += deltaTime;
        _accumulatedFrames++;

        if (_accumulatedTime < FPS_UPDATE_INTERVAL_SECONDS)
            return;

        SmoothFramesPerSecond = _accumulatedFrames / _accumulatedTime;
        SmoothDeltaTime = _accumulatedTime / _accumulatedFrames;

        _accumulatedTime = 0f;
        _accumulatedFrames = 0;
    }


}



