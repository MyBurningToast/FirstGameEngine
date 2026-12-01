using Engine.Renderer;

public static class TestTextures // Textures made in code
{
    // 8 by 8. Asymmetric to show if a texture is mirrored, flipped or rotated
    private static readonly string[] _glyphF =
    [
        "XXXXXX..",
        "XX......",
        "XX......",
        "XXXXX...",
        "XX......",
        "XX......",
        "XX......",
        "........",
    ];

    public static Texture2D Checkerboard(string name, int size, int cellSize, (byte R, byte G, byte B) a, (byte R, byte G, byte B) b)
    {
        var pixels = new byte[size * size * 4];
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var c = (x / cellSize + y / cellSize) % 2 == 0 ? a : b;
                SetPixel(pixels, size, x, y, c.R, c.G, c.B, 255);
            }
        }
        return Texture2D.Create(size, size, pixels, name);
    }

    //A white disc that fades out towards its edge. Tests how transparency blends
    public static Texture2D SoftBlob(string name, int size)
    {
        var pixels = new byte[size * size * 4];
        var center = (size - 1) / 2f;
        var radius = size / 2f;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var distance = MathF.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                var alpha = Math.Clamp(1f - distance / radius, 0f, 1f);
                SetPixel(pixels, size, x, y, 255, 255, 255, (byte)(alpha * 255f));
            }
        }
        return Texture2D.Create(size, size, pixels, name);
    }

    // A grid of coloured cells, each has a dark border and the letter F
    public static Texture2D SpriteSheet(string name, int cols, int rows, int cellSize)
    {
        var width = cols * cellSize;
        var height = rows * cellSize;
        var pixels = new byte[width * height * 4];
        var glyphOffset = (cellSize - 8) / 2;

        for (var cellY = 0; cellY < rows; cellY++)
        {
            for (var cellX = 0; cellX < cols; cellX++)
            {
                var (r, g, b) = HsvToRgb((cellY * cols + cellX) / (float)(cols * rows), 0.55f, 0.95f);

                for (var y = 0; y < cellSize; y++)
                {
                    for (var x = 0; x < cellSize; x++)
                    {
                        var onBorder = x == 0 || y == 0 || x == cellSize - 1 || y == cellSize - 1;
                        var glyphX = x - glyphOffset;
                        var glyphY = y - glyphOffset;
                        var onGlyph = glyphX is >= 0 and < 8 && glyphY is >= 0 and < 8 && _glyphF[glyphY][glyphX] == 'X';

                        if (onBorder) SetPixel(pixels, width, cellX * cellSize + x, cellY * cellSize + y, 255, 255, 255, 255);
                        else if (onGlyph) SetPixel(pixels, width, cellX * cellSize + x, cellY * cellSize + y, 0, 0, 0, 255);
                        else SetPixel(pixels, width, cellX * cellSize + x, cellY * cellSize + y, r, g, b, 255);
                    }
                }
            }
        }
        return Texture2D.Create(width, height, pixels, name);
    }

    private static void SetPixel(byte[] pixels, int width, int x, int y, byte r, byte g, byte b, byte a)
    {
        var i = (y * width + x) * 4;
        pixels[i + 0] = r;
        pixels[i + 1] = g;
        pixels[i + 2] = b;
        pixels[i + 3] = a;
    }

    private static (byte R, byte G, byte B) HsvToRgb(float h, float s, float v)
    {
        var sector = (int)MathF.Floor(h * 6f);
        var f = h * 6f - sector;
        var p = v * (1f - s);
        var q = v * (1f - f * s);
        var t = v * (1f - (1f - f) * s);

        var (r, g, b) = (sector % 6) switch
        {
            0 => (v, t, p),
            1 => (q, v, p),
            2 => (p, v, t),
            3 => (p, q, v),
            4 => (t, p, v),
            _ => (v, p, q),
        };
        return ((byte)(r * 255f), (byte)(g * 255f), (byte)(b * 255f));
    }
}

