namespace ToastEngine;

public readonly record struct Timestep(float Seconds)
{
    public float Milliseconds => Seconds * 1000f;

    public static implicit operator float(Timestep ts) => ts.Seconds;
}
