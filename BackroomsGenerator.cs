using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

public class BackroomsGenerator : MonoBehaviour
{
    [Header("Основные ссылки")]
    [SerializeField] private Transform player;

    [Header("Размер мира")]
    [Min(6)] public int chunkSize = 12;
    [Min(2f)] public float cellSize = 4f;
    [Min(2.2f)] public float ceilingHeight = 3.15f;
    [Range(1, 6)] public int renderDistance = 3;
    [Range(0, 3)] public int unloadExtraDistance = 1;

    [Header("Загрузка чанков")]
    [Range(1, 8)] public int maxChunksPerFrame = 2;
    [Range(1f, 30f)] public float chunkBudgetMilliseconds = 6f;
    [Range(0, 3)] public int startSyncRadius = 1;

    [Header("Планировка")]
    public int seed = 197134;
    [Range(0.01f, 0.3f)] public float layoutNoiseScale = 0.075f;
    [Range(0.1f, 0.8f)] public float openThreshold = 0.48f;
    [Range(7, 30)] public int corridorSpacingX = 13;
    [Range(7, 30)] public int corridorSpacingZ = 17;
    [Range(1, 3)] public int corridorWidth = 1;

    [Header("Огромные залы")]
    public bool generateHalls = true;
    [Range(30, 80)] public int hallRegionSize = 44;
    [Range(0f, 1f)] public float hallChance = 0.2f;
    [Range(3, 8)] public int hallPillarSpacing = 4;

    [Header("Биомы")]
    public bool useBiomes = true;
    [Range(0.004f, 0.05f)] public float biomeNoiseScale = 0.012f;

    [Header("Архитектура")]
    [Range(0f, 0.3f)] public float pillarChance = 0.055f;
    [Range(0f, 0.3f)] public float alcoveChance = 0.06f;
    [Range(0f, 0.25f)] public float pipeChance = 0.035f;

    [Header("Повреждения")]
    [Range(0f, 0.5f)] public float tornWallpaperChance = 0.11f;
    [Range(0f, 0.5f)] public float wallStainChance = 0.13f;
    [Range(0f, 0.5f)] public float floorStainChance = 0.12f;
    [Range(0f, 0.2f)] public float ceilingDamageChance = 0.035f;

    [Header("Освещение")]
    [Range(2, 8)] public int lampSpacing = 3;
    [Range(3, 12)] public int realLightSpacing = 6;
    [Range(0f, 1f)] public float brokenLampChance = 0.075f;
    [Range(0f, 1f)] public float flickeringLampChance = 0.13f;
    [Range(0f, 5f)] public float lightIntensity = 1.5f;
    [Range(3f, 14f)] public float lightRange = 7.5f;

    [Header("Атмосфера")]
    public bool configureAtmosphere = true;
    public Color fogColor = new Color(0.29f, 0.27f, 0.12f);
    [Range(0f, 0.08f)] public float fogDensity = 0.012f;
    public Color ambientColor = new Color(0.21f, 0.20f, 0.105f);
    [Range(0.2f, 5f)] public float atmosphereBlendSpeed = 1.5f;

    [Header("Предметы")]
    public GameObject[] propPrefabs;
    [Range(0f, 0.2f)] public float propChance = 0.018f;

    [Header("Защита")]
    public bool rescueFallenPlayer = true;
    public float fallLimitY = -5f;

    public Transform Player { get { return player; } }
    public float ChunkWorldSize { get { return chunkSize * cellSize; } }

    private readonly Dictionary<Vector2Int, BackroomsChunk> activeChunks =
        new Dictionary<Vector2Int, BackroomsChunk>();

    private readonly List<Vector2Int> pendingChunks = new List<Vector2Int>();
    private readonly HashSet<Vector2Int> pendingSet = new HashSet<Vector2Int>();
    private readonly List<Vector2Int> removalBuffer = new List<Vector2Int>();

    private Vector2Int currentPlayerChunk;
    private MaterialSet materials;

    private void Awake()
    {
        if (player == null)
        {
            Camera mainCamera = Camera.main;

            if (mainCamera != null)
                player = mainCamera.transform.root;
        }

        materials = BackroomsMaterialFactory.Create(seed);

        if (configureAtmosphere)
            ConfigureAtmosphere();
    }

    private void Start()
    {
        if (player == null)
        {
            UnityEngine.Debug.LogError(
                "BackroomsGenerator: назначь Player в инспекторе.", this);

            enabled = false;
            return;
        }

        currentPlayerChunk = WorldToChunk(player.position);
        RefreshRequiredChunks();
        BuildStartChunksSynchronously();
    }

    private void Update()
    {
        Vector2Int newChunk = WorldToChunk(player.position);

        if (newChunk != currentPlayerChunk)
        {
            currentPlayerChunk = newChunk;
            RefreshRequiredChunks();
        }

        BuildPendingChunks();
        UpdateAtmosphereForPlayer();
        RescuePlayerIfFallen();
    }

    private void RefreshRequiredChunks()
    {
        for (int z = -renderDistance; z <= renderDistance; z++)
        {
            for (int x = -renderDistance; x <= renderDistance; x++)
            {
                Vector2Int coordinate =
                    currentPlayerChunk + new Vector2Int(x, z);

                if (activeChunks.ContainsKey(coordinate))
                    continue;

                if (pendingSet.Add(coordinate))
                    pendingChunks.Add(coordinate);
            }
        }

        for (int i = pendingChunks.Count - 1; i >= 0; i--)
        {
            if (ChunkDistance(pendingChunks[i]) > renderDistance)
            {
                pendingSet.Remove(pendingChunks[i]);
                pendingChunks.RemoveAt(i);
            }
        }

        int unloadDistance = renderDistance + unloadExtraDistance;
        removalBuffer.Clear();

        foreach (KeyValuePair<Vector2Int, BackroomsChunk> pair in activeChunks)
        {
            if (ChunkDistance(pair.Key) > unloadDistance)
                removalBuffer.Add(pair.Key);
        }

        for (int i = 0; i < removalBuffer.Count; i++)
        {
            Vector2Int coordinate = removalBuffer[i];
            BackroomsChunk chunk = activeChunks[coordinate];

            activeChunks.Remove(coordinate);

            if (chunk != null)
                Destroy(chunk.gameObject);
        }
    }

    private void BuildStartChunksSynchronously()
    {
        for (int z = -startSyncRadius; z <= startSyncRadius; z++)
        {
            for (int x = -startSyncRadius; x <= startSyncRadius; x++)
            {
                Vector2Int coordinate =
                    currentPlayerChunk + new Vector2Int(x, z);

                if (activeChunks.ContainsKey(coordinate))
                    continue;

                if (pendingSet.Remove(coordinate))
                    pendingChunks.Remove(coordinate);

                BuildChunk(coordinate);
            }
        }
    }

    private void BuildPendingChunks()
    {
        if (pendingChunks.Count == 0)
            return;

        Stopwatch timer = Stopwatch.StartNew();
        int built = 0;

        while (pendingChunks.Count > 0 && built < maxChunksPerFrame)
        {
            int nearest = FindNearestPendingIndex();
            Vector2Int coordinate = pendingChunks[nearest];

            pendingChunks.RemoveAt(nearest);
            pendingSet.Remove(coordinate);

            if (activeChunks.ContainsKey(coordinate))
                continue;

            if (ChunkDistance(coordinate) > renderDistance)
                continue;

            BuildChunk(coordinate);
            built++;

            if (timer.Elapsed.TotalMilliseconds > chunkBudgetMilliseconds)
                break;
        }
    }

    private int FindNearestPendingIndex()
    {
        int bestIndex = 0;
        int bestDistance = int.MaxValue;

        for (int i = 0; i < pendingChunks.Count; i++)
        {
            Vector2Int delta = pendingChunks[i] - currentPlayerChunk;
            int distance = delta.x * delta.x + delta.y * delta.y;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    private void BuildChunk(Vector2Int coordinate)
    {
        GameObject chunkObject = new GameObject(
            "Backrooms Chunk [" + coordinate.x + ", " + coordinate.y + "]");

        chunkObject.transform.SetParent(transform, false);

        chunkObject.transform.position = new Vector3(
            coordinate.x * ChunkWorldSize,
            0f,
            coordinate.y * ChunkWorldSize);

        BackroomsChunk chunk = chunkObject.AddComponent<BackroomsChunk>();
        chunk.Build(this, coordinate, materials);

        activeChunks.Add(coordinate, chunk);
    }

    private int ChunkDistance(Vector2Int coordinate)
    {
        return Mathf.Max(
            Mathf.Abs(coordinate.x - currentPlayerChunk.x),
            Mathf.Abs(coordinate.y - currentPlayerChunk.y));
    }

    public Vector2Int WorldToChunk(Vector3 worldPosition)
    {
        return new Vector2Int(
            Mathf.FloorToInt(worldPosition.x / ChunkWorldSize),
            Mathf.FloorToInt(worldPosition.z / ChunkWorldSize));
    }

    public bool IsCellOpen(int globalX, int globalZ)
    {
        if (Mathf.Abs(globalX) <= 3 && Mathf.Abs(globalZ) <= 3)
            return true;

        int corridorX = PositiveModulo(globalX, corridorSpacingX);
        int corridorZ = PositiveModulo(globalZ, corridorSpacingZ);

        if (corridorX < corridorWidth || corridorZ < corridorWidth)
            return true;

        if (generateHalls && IsHallCell(globalX, globalZ))
            return true;

        bool besideCorridorX =
            corridorX == corridorWidth ||
            corridorX == corridorSpacingX - 1;

        bool besideCorridorZ =
            corridorZ == corridorWidth ||
            corridorZ == corridorSpacingZ - 1;

        if ((besideCorridorX || besideCorridorZ) &&
            Roll(globalX, globalZ, 4401, alcoveChance))
        {
            return true;
        }

        float broadNoise = Mathf.PerlinNoise(
            (globalX + seed * 0.0137f) * layoutNoiseScale,
            (globalZ - seed * 0.0173f) * layoutNoiseScale);

        float roomNoise = Mathf.PerlinNoise(
            (globalX - seed * 0.031f) * layoutNoiseScale * 0.37f,
            (globalZ + seed * 0.023f) * layoutNoiseScale * 0.37f);

        float detailNoise = Mathf.PerlinNoise(
            (globalX + seed) * layoutNoiseScale * 1.83f,
            (globalZ - seed) * layoutNoiseScale * 1.83f);

        if (roomNoise > 0.69f)
            return true;

        float value = broadNoise * 0.72f + detailNoise * 0.28f;

        return value > openThreshold;
    }

    private bool TryGetHall(
        int regionX,
        int regionZ,
        out int minX,
        out int minZ,
        out int maxX,
        out int maxZ)
    {
        minX = 0;
        minZ = 0;
        maxX = 0;
        maxZ = 0;

        if (regionX == 0 && regionZ == 0)
            return false;

        if (!Roll(regionX, regionZ, 5001, hallChance))
            return false;

        int regionSize = hallRegionSize;

        int width = 14 + Mathf.FloorToInt(
            Hash01(regionX, regionZ, 5002) * 16f);

        int depth = 12 + Mathf.FloorToInt(
            Hash01(regionX, regionZ, 5003) * 14f);

        width = Mathf.Min(width, regionSize - 6);
        depth = Mathf.Min(depth, regionSize - 6);

        int freeX = Mathf.Max(1, regionSize - width - 4);
        int freeZ = Mathf.Max(1, regionSize - depth - 4);

        minX = regionX * regionSize + 2 +
            Mathf.FloorToInt(Hash01(regionX, regionZ, 5004) * freeX);

        minZ = regionZ * regionSize + 2 +
            Mathf.FloorToInt(Hash01(regionX, regionZ, 5005) * freeZ);

        maxX = minX + width - 1;
        maxZ = minZ + depth - 1;

        return true;
    }

    public bool IsHallCell(int globalX, int globalZ)
    {
        int regionX = FloorDiv(globalX, hallRegionSize);
        int regionZ = FloorDiv(globalZ, hallRegionSize);

        int minX, minZ, maxX, maxZ;

        if (!TryGetHall(regionX, regionZ, out minX, out minZ, out maxX, out maxZ))
            return false;

        return globalX >= minX && globalX <= maxX &&
               globalZ >= minZ && globalZ <= maxZ;
    }

    public bool IsHallPillar(int globalX, int globalZ)
    {
        if (!generateHalls)
            return false;

        int regionX = FloorDiv(globalX, hallRegionSize);
        int regionZ = FloorDiv(globalZ, hallRegionSize);

        int minX, minZ, maxX, maxZ;

        if (!TryGetHall(regionX, regionZ, out minX, out minZ, out maxX, out maxZ))
            return false;

        if (globalX < minX + 2 || globalX > maxX - 2 ||
            globalZ < minZ + 2 || globalZ > maxZ - 2)
            return false;

        return (globalX - minX) % hallPillarSpacing == 2 &&
               (globalZ - minZ) % hallPillarSpacing == 2;
    }

    public BackroomsBiome GetBiome(int globalX, int globalZ)
    {
        if (!useBiomes)
            return BackroomsBiome.ForType(BiomeType.Classic);

        if (Mathf.Abs(globalX) <= 6 && Mathf.Abs(globalZ) <= 6)
            return BackroomsBiome.ForType(BiomeType.Classic);

        float n = Mathf.PerlinNoise(
            (globalX + seed * 0.013f) * biomeNoiseScale,
            (globalZ - seed * 0.017f) * biomeNoiseScale);

        float m = Mathf.PerlinNoise(
            (globalX - seed) * biomeNoiseScale * 2.3f,
            (globalZ + seed) * biomeNoiseScale * 2.3f);

        float v = n * 0.8f + m * 0.2f;

        if (v < 0.30f) return BackroomsBiome.ForType(BiomeType.Classic);
        if (v < 0.45f) return BackroomsBiome.ForType(BiomeType.DarkHalls);
        if (v < 0.58f) return BackroomsBiome.ForType(BiomeType.Warehouse);
        if (v < 0.72f) return BackroomsBiome.ForType(BiomeType.Flooded);
        if (v < 0.86f) return BackroomsBiome.ForType(BiomeType.Parking);

        return BackroomsBiome.ForType(BiomeType.PipeDreams);
    }

    public bool Roll(int globalX, int globalZ, int salt, float probability)
    {
        return Hash01(globalX, globalZ, salt) < probability;
    }

    public float Hash01(int x, int z, int salt)
    {
        unchecked
        {
            uint hash = (uint)x * 374761393u;
            hash += (uint)z * 668265263u;
            hash += (uint)seed * 1442695041u;
            hash += (uint)salt * 2246822519u;

            hash = (hash ^ (hash >> 13)) * 1274126177u;
            hash ^= hash >> 16;

            return (hash & 0x00FFFFFFu) / 16777215f;
        }
    }

    private static int PositiveModulo(int value, int modulo)
    {
        if (modulo <= 0)
            return 0;

        int result = value % modulo;

        return result < 0 ? result + modulo : result;
    }

    private static int FloorDiv(int value, int divisor)
    {
        int result = value / divisor;

        if ((value % divisor != 0) && ((value < 0) != (divisor < 0)))
            result--;

        return result;
    }

    private void ConfigureAtmosphere()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;

        RenderSettings.ambientMode =
            UnityEngine.Rendering.AmbientMode.Flat;

        RenderSettings.ambientLight = ambientColor;
    }

    private void UpdateAtmosphereForPlayer()
    {
        if (!configureAtmosphere)
            return;

        Vector3 p = player.position;

        int gx = Mathf.FloorToInt(p.x / cellSize);
        int gz = Mathf.FloorToInt(p.z / cellSize);

        BackroomsBiome biome = GetBiome(gx, gz);

        Color targetFog = fogColor;
        Color targetAmbient = ambientColor;
        float targetDensity = fogDensity;

        switch (biome.type)
        {
            case BiomeType.DarkHalls:
                targetFog = new Color(0.08f, 0.075f, 0.04f);
                targetAmbient = ambientColor * 0.45f;
                targetDensity = fogDensity * 2.1f;
                break;

            case BiomeType.Flooded:
                targetFog = new Color(0.14f, 0.2f, 0.21f);
                targetAmbient = new Color(0.12f, 0.17f, 0.17f);
                targetDensity = fogDensity * 1.5f;
                break;

            case BiomeType.Warehouse:
                targetFog = new Color(0.22f, 0.2f, 0.13f);
                targetAmbient = ambientColor * 0.9f;
                targetDensity = fogDensity * 0.7f;
                break;

            case BiomeType.Parking:
                targetFog = new Color(0.13f, 0.15f, 0.18f);
                targetAmbient = new Color(0.13f, 0.15f, 0.18f);
                targetDensity = fogDensity * 0.95f;
                break;

            case BiomeType.PipeDreams:
                targetFog = new Color(0.17f, 0.13f, 0.07f);
                targetAmbient = new Color(0.17f, 0.13f, 0.07f);
                targetDensity = fogDensity * 1.2f;
                break;
        }

        float blend = 1f - Mathf.Exp(-atmosphereBlendSpeed * Time.deltaTime);

        RenderSettings.fogColor =
            Color.Lerp(RenderSettings.fogColor, targetFog, blend);

        RenderSettings.fogDensity =
            Mathf.Lerp(RenderSettings.fogDensity, targetDensity, blend);

        RenderSettings.ambientLight =
            Color.Lerp(RenderSettings.ambientLight, targetAmbient, blend);
    }

    private void RescuePlayerIfFallen()
    {
        if (!rescueFallenPlayer)
            return;

        if (player.position.y >= fallLimitY)
            return;

        CharacterController controller =
            player.GetComponent<CharacterController>();

        Vector3 start = new Vector3(cellSize * 0.5f, 0.1f, cellSize * 0.5f);

        if (controller != null)
            controller.enabled = false;

        player.position = start;

        if (controller != null)
            controller.enabled = true;
    }

    private void OnValidate()
    {
        chunkSize = Mathf.Max(6, chunkSize);
        cellSize = Mathf.Max(2f, cellSize);
        ceilingHeight = Mathf.Max(2.2f, ceilingHeight);
        renderDistance = Mathf.Clamp(renderDistance, 1, 6);
        corridorWidth = Mathf.Clamp(corridorWidth, 1, 3);
        hallRegionSize = Mathf.Max(30, hallRegionSize);
    }

    private void OnDrawGizmosSelected()
    {
        if (player == null)
            return;

        Vector2Int c = Application.isPlaying
            ? currentPlayerChunk
            : WorldToChunk(player.position);

        float size = ChunkWorldSize;
        float side = (renderDistance * 2 + 1) * size;

        Vector3 center = new Vector3(
            (c.x + 0.5f) * size,
            ceilingHeight * 0.5f,
            (c.y + 0.5f) * size);

        Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.6f);
        Gizmos.DrawWireCube(center, new Vector3(side, ceilingHeight, side));
    }
}

[System.Serializable]
public class MaterialSet
{
    public Material wallpaper;
    public Material carpet;
    public Material ceiling;
    public Material baseboard;
    public Material darkBacking;
    public Material wallpaperTear;
    public Material floorStain;
    public Material wallStain;
    public Material lamp;
    public Material brokenLamp;
    public Material metal;
}