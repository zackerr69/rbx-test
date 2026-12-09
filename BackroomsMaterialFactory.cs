using UnityEngine;

public static class BackroomsMaterialFactory
{
    private const int TextureSize = 256;

    public static MaterialSet Create(int seed)
    {
        MaterialSet set = new MaterialSet
        {
            wallpaper = CreateWallpaper(seed),
            carpet = CreateCarpet(seed + 100),
            ceiling = CreateCeiling(seed + 200),
            baseboard = CreateFlatMaterial(
                              "Old Brown Baseboard",
                              new Color(0.18f, 0.135f, 0.055f),
                              0.07f, 0f),
            darkBacking = CreateFlatMaterial(
                              "Wallpaper Dark Backing",
                              new Color(0.105f, 0.075f, 0.031f),
                              0.02f, 0f),
            wallpaperTear = CreateFlatMaterial(
                              "Torn Wallpaper Edge",
                              new Color(0.48f, 0.43f, 0.19f),
                              0.03f, 0f),
            floorStain = CreateFlatMaterial(
                              "Wet Carpet Stain",
                              new Color(0.105f, 0.085f, 0.025f),
                              0.28f, 0f),
            wallStain = CreateFlatMaterial(
                              "Wall Stain",
                              new Color(0.19f, 0.15f, 0.045f),
                              0.02f, 0f),
            lamp = CreateEmissiveMaterial(),
            brokenLamp = CreateFlatMaterial(
                              "Broken Lamp",
                              new Color(0.13f, 0.125f, 0.085f),
                              0.16f, 0.15f),
            metal = CreateFlatMaterial(
                              "Dirty Metal",
                              new Color(0.18f, 0.17f, 0.125f),
                              0.34f, 0.68f)
        };

        return set;
    }

    // ─── Wallpaper ───────────────────────────────────────────────────────────

    private static Material CreateWallpaper(int seed)
    {
        Texture2D texture = CreateTexture("Procedural Wallpaper");
        System.Random rng = new System.Random(seed);

        Color baseColour = new Color(0.57f, 0.53f, 0.205f);

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float stripe =
                    Mathf.Sin(x * 0.245f) * 0.025f +
                    Mathf.Sin(x * 0.49f) * 0.012f;

                float verticalGrime =
                    Mathf.PerlinNoise(
                        x * 0.025f + seed,
                        y * 0.007f) * 0.095f;

                float fineNoise = ((float)rng.NextDouble() - 0.5f) * 0.055f;

                float lowerDirt =
                    Mathf.InverseLerp(
                        TextureSize,
                        TextureSize * 0.55f,
                        y) * 0.075f;

                Color c = baseColour;
                c.r += stripe + fineNoise - verticalGrime * 0.45f - lowerDirt;
                c.g += stripe + fineNoise - verticalGrime * 0.52f - lowerDirt * 0.9f;
                c.b += stripe + fineNoise - verticalGrime * 0.20f - lowerDirt * 0.25f;

                texture.SetPixel(x, y, c);
            }
        }

        texture.Apply(true, false);

        Material mat = CreateLitMaterial("Yellow Wallpaper");
        SetBaseTexture(mat, texture);
        SetBaseColour(mat, Color.white);
        SetSmoothness(mat, 0.035f);
        return mat;
    }

    // ─── Carpet ──────────────────────────────────────────────────────────────

    private static Material CreateCarpet(int seed)
    {
        Texture2D texture = CreateTexture("Procedural Carpet");
        System.Random rng = new System.Random(seed);

        Color baseColour = new Color(0.255f, 0.225f, 0.105f);

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float broad = Mathf.PerlinNoise(
                    x * 0.032f + seed,
                    y * 0.032f + seed * 0.5f);

                float fibre =
                    Mathf.Sin((x + y * 0.37f) * 1.7f) * 0.018f;

                float grain = ((float)rng.NextDouble() - 0.5f) * 0.11f;

                float offset = (broad - 0.5f) * 0.105f + fibre + grain;

                Color c = baseColour;
                c.r += offset;
                c.g += offset;
                c.b += offset;

                texture.SetPixel(x, y, c);
            }
        }

        texture.Apply(true, false);

        Material mat = CreateLitMaterial("Damp Yellow Carpet");
        SetBaseTexture(mat, texture);
        SetBaseColour(mat, Color.white);
        SetSmoothness(mat, 0.06f);
        return mat;
    }

    // ─── Ceiling ─────────────────────────────────────────────────────────────

    private static Material CreateCeiling(int seed)
    {
        Texture2D texture = CreateTexture("Procedural Ceiling");
        System.Random rng = new System.Random(seed);

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                bool seamX = (x % 64) <= 2;
                bool seamY = (y % 64) <= 2;

                float noise = ((float)rng.NextDouble() - 0.5f) * 0.075f;

                float stain = Mathf.PerlinNoise(
                    x * 0.018f + seed,
                    y * 0.018f - seed);

                Color c = new Color(
                    0.48f + noise,
                    0.465f + noise,
                    0.31f + noise);

                if (seamX || seamY)
                {
                    c.r *= 0.58f;
                    c.g *= 0.58f;
                    c.b *= 0.58f;
                }

                if (stain > 0.72f)
                {
                    float amount =
                        Mathf.InverseLerp(0.72f, 1f, stain) * 0.18f;

                    c.r -= amount * 0.40f;
                    c.g -= amount * 0.55f;
                    c.b -= amount * 0.15f;
                }

                texture.SetPixel(x, y, c);
            }
        }

        texture.Apply(true, false);

        Material mat = CreateLitMaterial("Old Ceiling Tiles");
        SetBaseTexture(mat, texture);
        SetBaseColour(mat, Color.white);
        SetSmoothness(mat, 0.025f);
        return mat;
    }

    // ─── Emissive lamp ───────────────────────────────────────────────────────

    private static Material CreateEmissiveMaterial()
    {
        Material mat = CreateLitMaterial("Fluorescent Lamp");
        Color lampCol = new Color(1f, 0.91f, 0.56f);

        SetBaseColour(mat, lampCol);
        SetSmoothness(mat, 0.48f);

        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", lampCol * 3.4f);
        }

        return mat;
    }

    // ─── Flat / PBR material ─────────────────────────────────────────────────

    private static Material CreateFlatMaterial(
        string name,
        Color colour,
        float smoothness,
        float metallic)
    {
        Material mat = CreateLitMaterial(name);
        SetBaseColour(mat, colour);
        SetSmoothness(mat, smoothness);
        SetMetallic(mat, metallic);
        return mat;
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private static Texture2D CreateTexture(string name)
    {
        var tex = new Texture2D(
            TextureSize, TextureSize,
            TextureFormat.RGBA32, true)
        {
            name = name,
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 4
        };

        return tex;
    }

    private static Material CreateLitMaterial(string name)
    {
        // Пробуем URP, потом Standard, потом Unlit как запасной.
        Shader shader =
            Shader.Find("Universal Render Pipeline/Lit") ??
            Shader.Find("Standard") ??
            Shader.Find("Unlit/Texture");

        return new Material(shader) { name = name };
    }

    private static void SetBaseTexture(Material mat, Texture tex)
    {
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
    }

    private static void SetBaseColour(Material mat, Color colour)
    {
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", colour);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", colour);
    }

    private static void SetSmoothness(Material mat, float value)
    {
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", value);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", value);
    }

    private static void SetMetallic(Material mat, float value)
    {
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", value);
    }
}