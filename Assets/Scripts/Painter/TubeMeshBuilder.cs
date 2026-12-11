using System.Collections.Generic;
using UnityEngine;

public class TubeMeshBuilder
{
    private readonly List<Vector3> _vertices = new List<Vector3>();
    private readonly List<Vector3> _normals = new List<Vector3>();
    private readonly List<Vector2> _uvs = new List<Vector2>();
    private readonly List<int> _triangles = new List<int>();

    private readonly Mesh _mesh;

    public TubeMeshBuilder(Mesh mesh)
    {
        _mesh = mesh;
        _mesh.MarkDynamic();
    }

    public void Build(List<Vector3> points, Transform space, float radius, int sides, float uvRepeatLength)
    {
        _vertices.Clear();
        _normals.Clear();
        _uvs.Clear();
        _triangles.Clear();
        _mesh.Clear();

        if (points.Count < 2) return;

        float distance = 0f;

        for (int i = 0; i < points.Count; i++)
        {
            Vector3 tangent;

            if(i == 0)
            {
                tangent = points[1] - points[0];
            }
            else if(i == points.Count - 1)
            {
                tangent = points[i] - points[i - 1];
            }
            else
            {
                tangent = points[i + 1] - points[i - 1];
            }

            if (i > 0)
            {
                distance += (points[i - 1] - points[i]).magnitude;
            }

            Quaternion rotation = Quaternion.LookRotation(tangent, Vector3.up);

            for (int j = 0; j <= sides; j++)
            {
                float angle = j / (float)sides * Mathf.PI * 2f;

                Vector3 outside = rotation * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);

                Vector3 addVertex = points[i] + outside * radius;
                _vertices.Add(space.InverseTransformPoint(addVertex));

                Vector3 addNormal = space.InverseTransformDirection(outside);
                _normals.Add(addNormal);

                Vector2 addUv =  new Vector2(distance / uvRepeatLength, j / (float)sides);
                _uvs.Add(addUv);
            }
        }

        for (int i = 0; i < points.Count - 1; i++)
        {
            for (int j = 0; j < sides; j++)
            {
                int a = i * (sides + 1) + j;
                int b = a + 1;

                int c = a + (sides + 1);
                int d = c + 1;

                _triangles.Add(a);
                _triangles.Add(b);
                _triangles.Add(c);

                _triangles.Add(b);
                _triangles.Add(d);
                _triangles.Add(c);
            }
        }

        _mesh.SetVertices(_vertices);
        _mesh.SetNormals(_normals);
        _mesh.SetUVs(0, _uvs);
        _mesh.SetTriangles(_triangles, 0);
        _mesh.RecalculateBounds();
    }

    public void Clear() => _mesh.Clear();
}