using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class BackroomsMeshBuilder
{
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<int> triangles = new List<int>();
    private readonly List<Vector2> uvs = new List<Vector2>();

    public int VertexCount
    {
        get { return vertices.Count; }
    }

    public void AddBox(
        Vector3 center,
        Vector3 size,
        float uvScale = 1f)
    {
        Vector3 half = size * 0.5f;

        Vector3 p000 = center + new Vector3(-half.x, -half.y, -half.z);
        Vector3 p001 = center + new Vector3(-half.x, -half.y, half.z);
        Vector3 p010 = center + new Vector3(-half.x, half.y, -half.z);
        Vector3 p011 = center + new Vector3(-half.x, half.y, half.z);

        Vector3 p100 = center + new Vector3(half.x, -half.y, -half.z);
        Vector3 p101 = center + new Vector3(half.x, -half.y, half.z);
        Vector3 p110 = center + new Vector3(half.x, half.y, -half.z);
        Vector3 p111 = center + new Vector3(half.x, half.y, half.z);

        AddQuad(
            p001,
            p101,
            p111,
            p011,
            size.x,
            size.y,
            uvScale);

        AddQuad(
            p100,
            p000,
            p010,
            p110,
            size.x,
            size.y,
            uvScale);

        AddQuad(
            p000,
            p001,
            p011,
            p010,
            size.z,
            size.y,
            uvScale);

        AddQuad(
            p101,
            p100,
            p110,
            p111,
            size.z,
            size.y,
            uvScale);

        AddQuad(
            p010,
            p011,
            p111,
            p110,
            size.x,
            size.z,
            uvScale);

        AddQuad(
            p000,
            p100,
            p101,
            p001,
            size.x,
            size.z,
            uvScale);
    }

    public void AddQuad(
        Vector3 bottomLeft,
        Vector3 bottomRight,
        Vector3 topRight,
        Vector3 topLeft,
        float width,
        float height,
        float uvScale = 1f)
    {
        int startIndex = vertices.Count;

        vertices.Add(bottomLeft);
        vertices.Add(bottomRight);
        vertices.Add(topRight);
        vertices.Add(topLeft);

        triangles.Add(startIndex);
        triangles.Add(startIndex + 1);
        triangles.Add(startIndex + 2);

        triangles.Add(startIndex);
        triangles.Add(startIndex + 2);
        triangles.Add(startIndex + 3);

        float u = Mathf.Max(0.001f, width * uvScale);
        float v = Mathf.Max(0.001f, height * uvScale);

        uvs.Add(new Vector2(0f, 0f));
        uvs.Add(new Vector2(u, 0f));
        uvs.Add(new Vector2(u, v));
        uvs.Add(new Vector2(0f, v));
    }

    public Mesh CreateMesh(string meshName)
    {
        Mesh mesh = new Mesh();
        mesh.name = meshName;

        if (vertices.Count > 65535)
            mesh.indexFormat = IndexFormat.UInt32;

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0, true);
        mesh.SetUVs(0, uvs);

        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();

        return mesh;
    }
}