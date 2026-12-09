using UnityEngine;

public enum BiomeType
{
    Classic,
    DarkHalls,
    Flooded,
    Warehouse,
    Parking,
    PipeDreams
}

public struct BackroomsBiome
{
    public BiomeType type;
    public bool lampAllowed;
    public Color lightColor;
    public float lightMultiplier;
    public float tearMultiplier;
    public float stainMultiplier;
    public float pipeMultiplier;
    public float brokenMultiplier;

    public static BackroomsBiome ForType(BiomeType type)
    {
        BackroomsBiome b = new BackroomsBiome();

        b.type = type;
        b.lampAllowed = true;
        b.lightColor = new Color(1f, 0.91f, 0.58f);
        b.lightMultiplier = 1f;
        b.tearMultiplier = 1f;
        b.stainMultiplier = 1f;
        b.pipeMultiplier = 1f;
        b.brokenMultiplier = 1f;

        switch (type)
        {
            case BiomeType.Classic:
                break;

            case BiomeType.DarkHalls:
                b.lightColor = new Color(0.85f, 0.78f, 0.55f);
                b.lightMultiplier = 0.45f;
                b.tearMultiplier = 1.6f;
                b.stainMultiplier = 1.4f;
                b.brokenMultiplier = 2.4f;
                break;

            case BiomeType.Flooded:
                b.lightColor = new Color(0.8f, 0.92f, 0.95f);
                b.lightMultiplier = 0.7f;
                b.tearMultiplier = 1.3f;
                b.stainMultiplier = 2.6f;
                b.pipeMultiplier = 1.8f;
                b.brokenMultiplier = 1.6f;
                break;

            case BiomeType.Warehouse:
                b.lightColor = new Color(1f, 0.95f, 0.78f);
                b.lightMultiplier = 1.15f;
                b.tearMultiplier = 0.4f;
                b.stainMultiplier = 0.7f;
                b.pipeMultiplier = 1.2f;
                break;

            case BiomeType.Parking:
                b.lightColor = new Color(0.78f, 0.86f, 1f);
                b.lightMultiplier = 0.9f;
                b.tearMultiplier = 0.2f;
                b.stainMultiplier = 1.2f;
                b.pipeMultiplier = 0.6f;
                break;

            case BiomeType.PipeDreams:
                b.lightColor = new Color(1f, 0.82f, 0.5f);
                b.lightMultiplier = 0.8f;
                b.tearMultiplier = 0.5f;
                b.stainMultiplier = 1.1f;
                b.pipeMultiplier = 4.5f;
                b.brokenMultiplier = 1.4f;
                break;
        }

        return b;
    }
}