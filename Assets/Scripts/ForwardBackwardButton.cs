
using UnityEngine;
using System.Collections.Generic;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TriangleMesh : MonoBehaviour
{
    [Header("Button Shape")]
    public float depth = 0.2f;

    [Range(0.02f, 0.3f)]
    public float cornerRadius = 0.12f;

    [Range(2, 12)]
    public int cornerSegments = 8;

    private Mesh generatedMesh;

    void Update()
    {
        GenerateMesh();
    }

    void GenerateMesh()
    {
        Vector2[] corners =
        {
            new Vector2(-0.5f, -0.5f),
            new Vector2(0.5f, -0.5f),
            new Vector2(0f, 0.5f)
        };

        List<Vector2> outline = new List<Vector2>();

        // Generate rounded corners
        for (int i = 0; i < 3; i++)
        {
            Vector2 prev = corners[(i + 2) % 3];
            Vector2 current = corners[i];
            Vector2 next = corners[(i + 1) % 3];

            float r = Mathf.Min(
                cornerRadius,
                Vector2.Distance(prev, current) * 0.4f,
                Vector2.Distance(next, current) * 0.4f
            );

            Vector2 incoming = Vector2.Lerp(
                current, prev,
                r / Vector2.Distance(current, prev)
            );

            Vector2 outgoing = Vector2.Lerp(
                current, next,
                r / Vector2.Distance(current, next)
            );

            for (int j = 0; j <= cornerSegments; j++)
            {
                float t = j / (float)cornerSegments;
                float u = 1f - t;

                Vector2 point =
                    u * u * incoming +
                    2f * u * t * current +
                    t * t * outgoing;

                outline.Add(point);
            }
        }

        int count = outline.Count;

        List<Vector3> vertices = new List<Vector3>();

        // Front vertices (Z = 0)
        foreach (Vector2 p in outline)
            vertices.Add(new Vector3(p.x, p.y, 0));

        // Back vertices (Z = depth)
        foreach (Vector2 p in outline)
            vertices.Add(new Vector3(p.x, p.y, depth));

        // Center points
        int frontCenter = vertices.Count;
        vertices.Add(new Vector3(0, -0.1f, 0));

        int backCenter = vertices.Count;
        vertices.Add(new Vector3(0, -0.1f, depth));

        List<int> triangles = new List<int>();

        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;

            // FRONT FACE: normal points toward -Z
            triangles.Add(frontCenter);
            triangles.Add(next);
            triangles.Add(i);

            // BACK FACE: normal points toward +Z
            triangles.Add(backCenter);
            triangles.Add(count + i);
            triangles.Add(count + next);

            // SIDE FACES
            triangles.Add(i);
            triangles.Add(next);
            triangles.Add(count + next);

            triangles.Add(i);
            triangles.Add(count + next);
            triangles.Add(count + i);
        }

        if (generatedMesh == null)
        {
            generatedMesh = new Mesh();
            generatedMesh.name = "Rounded Triangle";
        }

        generatedMesh.Clear();
        generatedMesh.SetVertices(vertices);
        generatedMesh.SetTriangles(triangles, 0);
        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = generatedMesh;
    }

    void OnDisable()
    {
        if (generatedMesh != null)
        {
            if (Application.isPlaying)
                Destroy(generatedMesh);
            else
                DestroyImmediate(generatedMesh);
        }
    }
}
