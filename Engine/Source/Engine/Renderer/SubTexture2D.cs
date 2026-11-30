using Brutal.Numerics;

namespace Engine.Renderer;

/// <summary>One sprite from a sheet</summary>
public sealed class SubTexture2D
{
    /// <summary>Source texture</summary>
    public Texture2D Texture { get; }
    /// <summary>Top left of the cell, (0, 0) is the top left of the texture</summary>
    public float2 UvMin { get; }
    /// <summary>Bottom right of the cell</summary>
    public float2 UvMax { get; }

    private SubTexture2D(Texture2D texture, float2 uvMin, float2 uvMax)
    {
        Texture = texture;
        UvMin = uvMin;
        UvMax = uvMax;
    }

    /// <summary>One sprite from an evenly spaced sheet, row 0 is the top</summary>
    public static SubTexture2D FromGrid(Texture2D texture, int col, int row, int cellWidth, int cellHeight, int cellsWide = 1, int cellsTall = 1)
    {
        if (cellWidth <= 0 || cellHeight <= 0 || cellsWide <= 0 || cellsTall <= 0)
            throw new ArgumentOutOfRangeException(nameof(cellWidth), "Cell sizes and spans must be above 0");

        var right = (col + cellsWide) * cellWidth;
        var bottom = (row + cellsTall) * cellHeight;
        if (col < 0 || row < 0 || right > texture.Width || bottom > texture.Height)
            throw new ArgumentOutOfRangeException(nameof(col),
                $"Cell ({col}, {row}) of {cellsWide}x{cellsTall} cells of {cellWidth}x{cellHeight} does not fit in the {texture.Width}x{texture.Height} texture");

        var size = new float2(texture.Width, texture.Height);
        var min = new float2(col * cellWidth, row * cellHeight) / size;
        var max = new float2(right, bottom) / size;
        return new SubTexture2D(texture, min, max);
    }
}


