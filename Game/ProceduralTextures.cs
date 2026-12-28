using Godot;

namespace RainyNightDefense.Game;

public static class ProceduralTextures
{
    public static StandardMaterial3D CreateWetAsphaltMaterial(Vector3 uvScale)
    {
        var tex = BuildNoiseTexture(128, new Color(0.11f, 0.13f, 0.16f), 0.045f, 401);
        var roughTex = BuildPuddleRoughnessTexture(128, 709);
        return new StandardMaterial3D
        {
            AlbedoTexture = tex,
            RoughnessTexture = roughTex,
            Roughness = 0.72f,
            Metallic = 0.14f,
            Uv1Scale = uvScale
        };
    }

    public static StandardMaterial3D CreateSidewalkMaterial(Vector3 uvScale)
    {
        var tex = BuildTileTexture(128, new Color(0.20f, 0.23f, 0.27f), new Color(0.10f, 0.12f, 0.15f), 32);
        return new StandardMaterial3D
        {
            AlbedoTexture = tex,
            Roughness = 0.56f,
            Metallic = 0.06f,
            Uv1Scale = uvScale
        };
    }

    public static StandardMaterial3D CreateShelterConcreteMaterial(Vector3 uvScale)
    {
        var tex = BuildTileTexture(128, new Color(0.22f, 0.24f, 0.26f), new Color(0.13f, 0.15f, 0.17f), 64);
        return new StandardMaterial3D
        {
            AlbedoTexture = tex,
            Roughness = 0.62f,
            Metallic = 0.08f,
            Uv1Scale = uvScale
        };
    }

    public static StandardMaterial3D CreateGroundSoilMaterial(Vector3 uvScale)
    {
        var tex = BuildNoiseTexture(128, new Color(0.10f, 0.13f, 0.13f), 0.04f, 991);
        return new StandardMaterial3D
        {
            AlbedoTexture = tex,
            Roughness = 0.85f,
            Uv1Scale = uvScale
        };
    }

    private static ImageTexture BuildNoiseTexture(int size, Color baseColor, float variance, int seed)
    {
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        var rng = new Random(seed);

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var n = ((float)rng.NextDouble() - 0.5f) * 2f * variance;
                var streak = MathF.Sin((x * 0.22f) + (y * 0.05f)) * (variance * 0.25f);
                var c = new Color(
                    Mathf.Clamp(baseColor.R + n + streak, 0f, 1f),
                    Mathf.Clamp(baseColor.G + n + streak, 0f, 1f),
                    Mathf.Clamp(baseColor.B + n + streak, 0f, 1f),
                    1f);
                img.SetPixel(x, y, c);
            }
        }

        return ImageTexture.CreateFromImage(img);
    }

    private static ImageTexture BuildPuddleRoughnessTexture(int size, int seed)
    {
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        var rng = new Random(seed);

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var wave = MathF.Sin(x * 0.045f + y * 0.02f) * MathF.Cos(y * 0.04f - x * 0.015f)
                         + 0.35f * MathF.Sin(x * 0.11f - y * 0.08f);
                var jitter = ((float)rng.NextDouble() - 0.5f) * 0.06f;
                var rough = MathF.Max(0.28f, 0.62f - wave * 0.16f + jitter);
                rough = Mathf.Clamp(rough, 0.24f, 0.88f);
                img.SetPixel(x, y, new Color(rough, rough, rough, 1f));
            }
        }

        return ImageTexture.CreateFromImage(img);
    }

    private static ImageTexture BuildTileTexture(int size, Color tileColor, Color seamColor, int tilePx)
    {
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        var rng = new Random(551);

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var isSeam = (x % tilePx == 0) || (y % tilePx == 0) || (x % tilePx == 1) || (y % tilePx == 1);
                var n = ((float)rng.NextDouble() - 0.5f) * 0.035f;
                var b = isSeam ? seamColor : tileColor;
                img.SetPixel(x, y, new Color(
                    Mathf.Clamp(b.R + n, 0f, 1f),
                    Mathf.Clamp(b.G + n, 0f, 1f),
                    Mathf.Clamp(b.B + n, 0f, 1f),
                    1f));
            }
        }

        return ImageTexture.CreateFromImage(img);
    }
}
