using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WheatHarvest
{
    internal sealed class MeshDraft
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color32> colors = new List<Color32>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();

        internal void Clear()
        {
            vertices.Clear();
            colors.Clear();
            uv.Clear();
            triangles.Clear();
        }

        private void Corner(Vector3 position, Color color, float wind)
        {
            vertices.Add(position);
            colors.Add(color);
            uv.Add(new Vector2(wind, 0f));
        }

        internal void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color,
            float windA = 0f, float windB = 0f, float windC = 0f)
        {
            Triangle(a, b, c, color, color, color, windA, windB, windC);
        }

        internal void Triangle(Vector3 a, Vector3 b, Vector3 c, Color colorA, Color colorB, Color colorC,
            float windA = 0f, float windB = 0f, float windC = 0f)
        {
            int start = vertices.Count;
            Corner(a, colorA, windA);
            Corner(b, colorB, windB);
            Corner(c, colorC, windC);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }

        internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color,
            float windA = 0f, float windB = 0f, float windC = 0f, float windD = 0f)
        {
            Quad(a, b, c, d, color, color, color, color, windA, windB, windC, windD);
        }

        internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colorA, Color colorB, Color colorC, Color colorD,
            float windA = 0f, float windB = 0f, float windC = 0f, float windD = 0f)
        {
            int start = vertices.Count;
            Corner(a, colorA, windA);
            Corner(b, colorB, windB);
            Corner(c, colorC, windC);
            Corner(d, colorD, windD);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        internal void Bicone(Vector3 center, Vector3 axis, float radius, Color color, float wind = 0f)
        {
            Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.normalized.y) > 0.9f
                ? Vector3.forward : Vector3.up).normalized * radius;
            Vector3 other = Vector3.Cross(axis, side).normalized * radius;
            Vector3 a = center + side, b = center + other, c = center - side, d = center - other;
            Vector3 upper = center + axis, lower = center - axis * .56f;
            Triangle(a, upper, b, color, wind, wind, wind);
            Triangle(b, upper, c, color * .91f, wind, wind, wind);
            Triangle(c, upper, d, color * .8f, wind, wind, wind);
            Triangle(d, upper, a, color * .95f, wind, wind, wind);
            Triangle(b, lower, a, color * .88f, wind, wind, wind);
            Triangle(c, lower, b, color * .79f, wind, wind, wind);
            Triangle(d, lower, c, color * .74f, wind, wind, wind);
            Triangle(a, lower, d, color * .86f, wind, wind, wind);
        }

        internal void Write(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        internal Mesh Create(string name)
        {
            Mesh mesh = new Mesh { name = name };
            Write(mesh);
            return mesh;
        }
    }
}
