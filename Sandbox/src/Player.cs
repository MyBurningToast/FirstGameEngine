using Brutal.Numerics;
using Engine;

public class Player
{
    private float _moveSpeed = 7f;
    public float2 Position { get; private set; }

    public void OnUpdate(Timestep ts)
    {
        var input = float2.Zero;

        if (Input.IsKeyPressed(KeyCode.W)) input.Y += 1;
        if (Input.IsKeyPressed(KeyCode.S)) input.Y -= 1;
        if (Input.IsKeyPressed(KeyCode.D)) input.X += 1;
        if (Input.IsKeyPressed(KeyCode.A)) input.X -= 1;

        if (input != float2.Zero)
        {
            input = float2.Normalize(input);
        }

        Position += input * _moveSpeed * ts;
    }
}
