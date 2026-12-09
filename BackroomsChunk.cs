using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class BackroomsChunk : MonoBehaviour
{
    private const float SeamOverlap = 0.025f;
    private const float WallOverlap = 0.06f;
    private const float WallThickness = 0.18f;

    private BackroomsGenerator generator;
    private Vector2Int coordinate;
    private MaterialSet materials;

    private BackroomsMeshBuilder floorMesh;
    private BackroomsMeshBuilder ceilingMesh;
    private BackroomsMeshBuilder wallMesh;
    private BackroomsMeshBuilder baseboardMesh;
    private BackroomsMeshBuilder tearBackingMesh;
    private BackroomsMeshBuilder wallpaperFlapMesh;
    private BackroomsMeshBuilder floorStainMesh;
    private BackroomsMeshBuilder wallStainMesh;
    private BackroomsMeshBuilder ceilingDamageMesh;
    private BackroomsMeshBuilder workingLampMesh;
    private BackroomsMeshBuilder brokenLampMesh;
    private BackroomsMeshBuilder metalMesh;

    private readonly List<Mesh> createdMeshes = new List<Mesh>();
    private readonly List<GameObject> generatedLights = new List<GameObject>();

    private bool hasBeenBuilt;

    public void Build(BackroomsGenerator sourceGenerator, Vector2Int chunkCoordinate, MaterialSet materialSet)
    {
        if (hasBeenBuilt)
            return;

        if (sourceGenerator == null)
        {
            Debug.LogError("BackroomsChunk: генератор не назначен.", this);
            return;
        }

        generator = sourceGenerator;
        coordinate = chunkCoordinate;
        materials = materialSet;

        InitialiseMeshBuilders();
        GenerateCells();
        CreateMeshes();

        hasBeenBuilt = true;
    }

    private void InitialiseMeshBuilders()
    {
        floorMesh = new BackroomsMeshBuilder();
        ceilingMesh = new BackroomsMeshBuilder();
        wallMesh = new BackroomsMeshBuilder();
        baseboardMesh = new BackroomsMeshBuilder();
        tearBackingMesh = new BackroomsMeshBuilder();
        wallpaperFlapMesh = new BackroomsMeshBuilder();
        floorStainMesh = new BackroomsMeshBuilder();
        wallStainMesh = new BackroomsMeshBuilder();
        ceilingDamageMesh = new BackroomsMeshBuilder();
        workingLampMesh = new BackroomsMeshBuilder();
        brokenLampMesh = new BackroomsMeshBuilder();
        metalMesh = new BackroomsMeshBuilder();
    }

    private void GenerateCells()
    {
        int size = generator.chunkSize;

        for (int localZ = 0; localZ < size; localZ++)
        {
            for (int localX = 0; localX < size; localX++)
            {
                int globalX = coordinate.x * size + localX;
                int globalZ = coordinate.y * size + localZ;

                if (!generator.IsCellOpen(globalX, globalZ))
                    continue;

                GenerateOpenCell(localX, localZ, globalX, globalZ);
            }
        }
    }

    private void GenerateOpenCell(int localX, int localZ, int globalX, int globalZ)
    {
        float cellSize = generator.cellSize;
        float ceilingHeight = generator.ceilingHeight;

        Vector3 center = new Vector3(
            localX * cellSize + cellSize * 0.5f,
            0f,
            localZ * cellSize + cellSize * 0.5f);

        BackroomsBiome biome = generator.GetBiome(globalX, globalZ);

        CreateFloor(center, cellSize);
        CreateCeiling(center, cellSize, ceilingHeight);
        GenerateCellWalls(center, globalX, globalZ, biome);
        GenerateFloorDamage(center, globalX, globalZ, biome);
        GenerateCeilingDetails(center, globalX, globalZ, biome);
        GeneratePillar(center, globalX, globalZ);
        GenerateProps(center, globalX, globalZ);
    }

    private void CreateFloor(Vector3 center, float cellSize)
    {
        floorMesh.AddBox(
            center + Vector3.down * 0.055f,
            new Vector3(cellSize + SeamOverlap, 0.11f, cellSize + SeamOverlap),
            0.42f);
    }

    private void CreateCeiling(Vector3 center, float cellSize, float ceilingHeight)
    {
        ceilingMesh.AddBox(
            center + Vector3.up * (ceilingHeight + 0.055f),
            new Vector3(cellSize + SeamOverlap, 0.11f, cellSize + SeamOverlap),
            0.5f);
    }

    private void GenerateCellWalls(Vector3 center, int globalX, int globalZ, BackroomsBiome biome)
    {
        bool eastOpen = generator.IsCellOpen(globalX + 1, globalZ);
        bool westOpen = generator.IsCellOpen(globalX - 1, globalZ);
        bool northOpen = generator.IsCellOpen(globalX, globalZ + 1);
        bool southOpen = generator.IsCellOpen(globalX, globalZ - 1);

        if (!eastOpen) CreateWall(center, Vector3.right, globalX, globalZ, 11, biome);
        if (!westOpen) CreateWall(center, Vector3.left, globalX, globalZ, 23, biome);
        if (!northOpen) CreateWall(center, Vector3.forward, globalX, globalZ, 37, biome);
        if (!southOpen) CreateWall(center, Vector3.back, globalX, globalZ, 53, biome);
    }

    private void CreateWall(Vector3 cellCenter, Vector3 direction, int globalX, int globalZ, int salt, BackroomsBiome biome)
    {
        float cellSize = generator.cellSize;
        float ceilingHeight = generator.ceilingHeight;

        Vector3 wallCenter = cellCenter
            + direction * (cellSize * 0.5f)
            + Vector3.up * (ceilingHeight * 0.5f);

        bool wallAlongZ = Mathf.Abs(direction.x) > 0.5f;
        float wallLength = cellSize + WallOverlap;
        float wallHeight = ceilingHeight + WallOverlap;

        Vector3 wallSize = wallAlongZ
            ? new Vector3(WallThickness, wallHeight, wallLength)
            : new Vector3(wallLength, wallHeight, WallThickness);

        wallMesh.AddBox(wallCenter, wallSize, 0.37f);

        CreateBaseboard(wallCenter, wallAlongZ, direction, cellSize);

        if (generator.Roll(globalX, globalZ, salt + 101,
                Mathf.Clamp01(generator.tornWallpaperChance * biome.tearMultiplier)))
            CreateTornWallpaper(wallCenter, direction, wallAlongZ, globalX, globalZ, salt);

        if (generator.Roll(globalX, globalZ, salt + 203,
                Mathf.Clamp01(generator.wallStainChance * biome.stainMultiplier)))
            CreateWallStain(wallCenter, direction, wallAlongZ, globalX, globalZ, salt);
    }

    private void CreateBaseboard(Vector3 wallCenter, bool wallAlongZ, Vector3 roomDir, float length)
    {
        Vector3 center = wallCenter;
        center.y = 0.115f;
        center -= roomDir * 0.082f;

        Vector3 size = wallAlongZ
            ? new Vector3(0.1f, 0.23f, length + WallOverlap)
            : new Vector3(length + WallOverlap, 0.23f, 0.1f);

        baseboardMesh.AddBox(center, size, 1f);
    }

    private void CreateTornWallpaper(Vector3 wallCenter, Vector3 direction, bool wallAlongZ, int globalX, int globalZ, int salt)
    {
        float rA = generator.Hash01(globalX, globalZ, salt + 301);
        float rB = generator.Hash01(globalX, globalZ, salt + 302);
        float rC = generator.Hash01(globalX, globalZ, salt + 303);

        float width = Mathf.Lerp(0.32f, 1.35f, rA);
        float tearHeight = Mathf.Lerp(0.35f, 1.75f, rB);
        float yPos = Mathf.Lerp(0.35f, 2.15f, rC);

        float sideOffset = Mathf.Lerp(-generator.cellSize * 0.28f, generator.cellSize * 0.28f, rB);

        Vector3 center = wallCenter;
        center.y = Mathf.Min(yPos, generator.ceilingHeight - tearHeight * 0.5f - 0.05f);

        if (wallAlongZ) center.z += sideOffset;
        else center.x += sideOffset;

        center -= direction * 0.102f;

        Vector3 backingSize = wallAlongZ
            ? new Vector3(0.025f, tearHeight, width)
            : new Vector3(width, tearHeight, 0.025f);

        tearBackingMesh.AddBox(center, backingSize, 0.8f);

        int strips = 2 + Mathf.FloorToInt(rC * 3f);

        for (int i = 0; i < strips; i++)
        {
            float sw = width / strips;
            float sh = tearHeight * Mathf.Lerp(0.12f, 0.42f,
                           generator.Hash01(globalX + i, globalZ, salt + 401));

            Vector3 sc = center;
            sc.y -= tearHeight * 0.5f;
            sc.y += sh * 0.5f;

            float lateral = -width * 0.5f + sw * 0.5f + sw * i;

            if (wallAlongZ) sc.z += lateral;
            else sc.x += lateral;

            sc -= direction * 0.02f;

            Vector3 ss = wallAlongZ
                ? new Vector3(0.018f, sh, sw * 0.82f)
                : new Vector3(sw * 0.82f, sh, 0.018f);

            wallpaperFlapMesh.AddBox(sc, ss, 1f);
        }
    }

    private void CreateWallStain(Vector3 wallCenter, Vector3 direction, bool wallAlongZ, int globalX, int globalZ, int salt)
    {
        float width = Mathf.Lerp(0.25f, 1.4f, generator.Hash01(globalX, globalZ, salt + 501));
        float stainHeight = Mathf.Lerp(0.18f, 0.85f, generator.Hash01(globalX, globalZ, salt + 502));

        Vector3 center = wallCenter;
        center.y = Mathf.Lerp(0.25f, generator.ceilingHeight - 0.4f,
                       generator.Hash01(globalX, globalZ, salt + 503));

        float lateral = Mathf.Lerp(-generator.cellSize * 0.3f, generator.cellSize * 0.3f,
                            generator.Hash01(globalX, globalZ, salt + 504));

        if (wallAlongZ) center.z += lateral;
        else center.x += lateral;

        center -= direction * 0.105f;

        Vector3 size = wallAlongZ
            ? new Vector3(0.015f, stainHeight, width)
            : new Vector3(width, stainHeight, 0.015f);

        wallStainMesh.AddBox(center, size, 0.7f);
    }

    private void GenerateFloorDamage(Vector3 center, int globalX, int globalZ, BackroomsBiome biome)
    {
        float chance = Mathf.Clamp01(generator.floorStainChance * biome.stainMultiplier);

        if (!generator.Roll(globalX, globalZ, 601, chance))
            return;

        float width = Mathf.Lerp(0.3f, generator.cellSize * 0.75f, generator.Hash01(globalX, globalZ, 602));
        float depth = Mathf.Lerp(0.25f, generator.cellSize * 0.55f, generator.Hash01(globalX, globalZ, 603));

        Vector3 sc = center;
        sc.y = 0.012f;
        sc.x += Mathf.Lerp(-generator.cellSize * 0.2f, generator.cellSize * 0.2f, generator.Hash01(globalX, globalZ, 604));
        sc.z += Mathf.Lerp(-generator.cellSize * 0.2f, generator.cellSize * 0.2f, generator.Hash01(globalX, globalZ, 605));

        floorStainMesh.AddBox(sc, new Vector3(width, 0.012f, depth), 0.5f);
    }

    private void GenerateCeilingDetails(Vector3 center, int globalX, int globalZ, BackroomsBiome biome)
    {
        bool lampCell =
            PositiveModulo(globalX, generator.lampSpacing) == 0 &&
            PositiveModulo(globalZ, generator.lampSpacing) == 0;

        if (lampCell && biome.lampAllowed)
            CreateLamp(center, globalX, globalZ, biome);

        if (generator.Roll(globalX, globalZ, 701,
                Mathf.Clamp01(generator.ceilingDamageChance * biome.tearMultiplier)))
            CreateCeilingDamage(center, globalX, globalZ);

        if (generator.Roll(globalX, globalZ, 704,
                Mathf.Clamp01(generator.pipeChance * biome.pipeMultiplier)))
            CreatePipe(center, globalX, globalZ);
    }

    private void CreateCeilingDamage(Vector3 center, int globalX, int globalZ)
    {
        Vector3 dc = center;
        dc.y = generator.ceilingHeight - 0.025f;

        float sx = Mathf.Lerp(0.3f, 1.25f, generator.Hash01(globalX, globalZ, 702));
        float sz = Mathf.Lerp(0.25f, 0.9f, generator.Hash01(globalX, globalZ, 703));

        ceilingDamageMesh.AddBox(dc, new Vector3(sx, 0.025f, sz), 0.7f);
    }

    private void CreatePipe(Vector3 center, int globalX, int globalZ)
    {
        bool alongX = generator.Hash01(globalX, globalZ, 705) > 0.5f;
        float pt = Mathf.Lerp(0.08f, 0.17f, generator.Hash01(globalX, globalZ, 706));

        Vector3 pc = center;
        pc.y = generator.ceilingHeight - 0.24f;

        Vector3 ps = alongX
            ? new Vector3(generator.cellSize + SeamOverlap, pt, pt)
            : new Vector3(pt, pt, generator.cellSize + SeamOverlap);

        metalMesh.AddBox(pc, ps, 1f);
    }

    private void CreateLamp(Vector3 center, int globalX, int globalZ, BackroomsBiome biome)
    {
        bool broken = generator.Roll(globalX, globalZ, 801,
                          Mathf.Clamp01(generator.brokenLampChance * biome.brokenMultiplier));
        bool rotate = generator.Hash01(globalX, globalZ, 802) > 0.5f;

        Vector3 lampCenter = center;
        lampCenter.y = generator.ceilingHeight - 0.12f;

        Vector3 lampSize = rotate
            ? new Vector3(0.33f, 0.07f, 2.25f)
            : new Vector3(2.25f, 0.07f, 0.33f);

        if (broken) brokenLampMesh.AddBox(lampCenter, lampSize, 1f);
        else workingLampMesh.AddBox(lampCenter, lampSize, 1f);

        bool realLightCell =
            PositiveModulo(globalX, generator.realLightSpacing) == 0 &&
            PositiveModulo(globalZ, generator.realLightSpacing) == 0;

        if (!broken && realLightCell)
            CreateRealLight(lampCenter, globalX, globalZ, biome);
    }

    private void CreateRealLight(Vector3 lampCenter, int globalX, int globalZ, BackroomsBiome biome)
    {
        GameObject go = new GameObject("Fluorescent Light");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = lampCenter + Vector3.down * 0.12f;

        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = biome.lightColor;
        l.intensity = generator.lightIntensity * biome.lightMultiplier;
        l.range = generator.lightRange;
        l.shadows = LightShadows.None;
        l.renderMode = LightRenderMode.Auto;

        generatedLights.Add(go);

        if (generator.Roll(globalX, globalZ, 803,
                Mathf.Clamp01(generator.flickeringLampChance * biome.brokenMultiplier)))
        {
            BackroomsLightFlicker flicker = go.AddComponent<BackroomsLightFlicker>();
            flicker.Configure(
                generator.Hash01(globalX, globalZ, 804) * 10f,
                generator.lightIntensity * biome.lightMultiplier);
        }
    }

    private void GeneratePillar(Vector3 center, int globalX, int globalZ)
    {
        bool hallPillar = generator.IsHallPillar(globalX, globalZ);
        bool randomPillar = generator.Roll(globalX, globalZ, 901, generator.pillarChance);

        if (!hallPillar && !randomPillar)
            return;

        bool eastOpen = generator.IsCellOpen(globalX + 1, globalZ);
        bool westOpen = generator.IsCellOpen(globalX - 1, globalZ);
        bool northOpen = generator.IsCellOpen(globalX, globalZ + 1);
        bool southOpen = generator.IsCellOpen(globalX, globalZ - 1);

        if (!(eastOpen && westOpen && northOpen && southOpen))
            return;

        float width = hallPillar
            ? 0.85f
            : Mathf.Lerp(0.38f, 0.72f, generator.Hash01(globalX, globalZ, 902));

        Vector3 pc = center;
        pc.y = generator.ceilingHeight * 0.5f;

        wallMesh.AddBox(pc,
            new Vector3(width, generator.ceilingHeight + WallOverlap, width),
            0.37f);

        baseboardMesh.AddBox(
            new Vector3(center.x, 0.11f, center.z),
            new Vector3(width + 0.1f, 0.22f, width + 0.1f),
            1f);
    }

    private void GenerateProps(Vector3 center, int globalX, int globalZ)
    {
        if (generator.propPrefabs == null || generator.propPrefabs.Length == 0)
            return;

        if (!generator.Roll(globalX, globalZ, 1001, generator.propChance))
            return;

        int index = Mathf.Clamp(
            Mathf.FloorToInt(generator.Hash01(globalX, globalZ, 1002) * generator.propPrefabs.Length),
            0,
            generator.propPrefabs.Length - 1);

        GameObject prefab = generator.propPrefabs[index];

        if (prefab == null)
            return;

        Vector3 lp = center;
        lp.x += Mathf.Lerp(-generator.cellSize * 0.25f, generator.cellSize * 0.25f, generator.Hash01(globalX, globalZ, 1003));
        lp.z += Mathf.Lerp(-generator.cellSize * 0.25f, generator.cellSize * 0.25f, generator.Hash01(globalX, globalZ, 1004));

        Quaternion rot = Quaternion.Euler(0f,
            Mathf.Floor(generator.Hash01(globalX, globalZ, 1005) * 4f) * 90f, 0f);

        GameObject inst = Instantiate(prefab, transform.TransformPoint(lp), rot, transform);
        inst.name = "Prop " + prefab.name;
    }

    private void CreateMeshes()
    {
        CreateMeshObject("Floor", floorMesh, materials?.carpet, true, true);
        CreateMeshObject("Ceiling", ceilingMesh, materials?.ceiling, true, true);
        CreateMeshObject("Walls", wallMesh, materials?.wallpaper, true, true);
        CreateMeshObject("Baseboards", baseboardMesh, materials?.baseboard, false, true);
        CreateMeshObject("Torn Wallpaper Backing", tearBackingMesh, materials?.darkBacking, false, true);
        CreateMeshObject("Wallpaper Flaps", wallpaperFlapMesh, materials?.wallpaperTear, false, true);
        CreateMeshObject("Floor Stains", floorStainMesh, materials?.floorStain, false, false);
        CreateMeshObject("Wall Stains", wallStainMesh, materials?.wallStain ?? materials?.floorStain, false, false);
        CreateMeshObject("Ceiling Damage", ceilingDamageMesh, materials?.darkBacking, false, true);
        CreateMeshObject("Working Lamps", workingLampMesh, materials?.lamp, false, false);
        CreateMeshObject("Broken Lamps", brokenLampMesh, materials?.brokenLamp, false, true);
        CreateMeshObject("Metal Details", metalMesh, materials?.metal, true, true);
    }

    private void CreateMeshObject(string objectName, BackroomsMeshBuilder builder, Material material, bool createCollider, bool castShadows)
    {
        if (builder == null || builder.VertexCount == 0)
            return;

        GameObject child = new GameObject(objectName);
        child.transform.SetParent(transform, false);

        Mesh mesh = builder.CreateMesh(objectName + " " + coordinate.x + " " + coordinate.y);
        createdMeshes.Add(mesh);

        MeshFilter mf = child.AddComponent<MeshFilter>();
        MeshRenderer mr = child.AddComponent<MeshRenderer>();

        mf.sharedMesh = mesh;
        mr.sharedMaterial = material;
        mr.receiveShadows = true;
        mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;

        if (createCollider)
        {
            MeshCollider mc = child.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            mc.convex = false;
        }
    }

    private static int PositiveModulo(int value, int modulo)
    {
        if (modulo <= 0) return 0;
        int r = value % modulo;
        return r < 0 ? r + modulo : r;
    }

    private void OnDestroy()
    {
        foreach (GameObject go in generatedLights)
            if (go != null) Destroy(go);

        generatedLights.Clear();

        foreach (Mesh m in createdMeshes)
            if (m != null) Destroy(m);

        createdMeshes.Clear();
    }
}