using System;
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

        internal int VertexCount => vertices.Count;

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

        internal void Tube(Func<float, Vector3> path, Func<float, Vector2> radius, Vector3 reference,
            int steps, int sides, Color color, bool closed = false)
        {
            var rings = new Vector3[steps + 1, sides];
            for (int row = 0; row <= steps; row++)
            {
                if (closed && row == steps)
                {
                    for (int side = 0; side < sides; side++)
                        rings[row,side]=rings[0,side];
                    break;
                }
                float t = row/(float)steps;
                Vector3 center = path(t);
                Vector3 tangent = (path(Mathf.Min(1f,t+.002f)) - path(Mathf.Max(0f,t-.002f))).normalized;
                Vector3 axis = Vector3.Cross(tangent,reference).normalized;
                Vector3 other = Vector3.Cross(tangent,axis);
                Vector2 width = radius(t);
                for (int side = 0; side < sides; side++)
                {
                    float angle = side*Mathf.PI*2f/sides;
                    rings[row,side] = center + axis*(Mathf.Cos(angle)*width.x) + other*(Mathf.Sin(angle)*width.y);
                }
            }
            for (int side = 0; side < sides; side++)
            {
                int next = (side+1)%sides;
                Color face = color*(.85f+.15f*Mathf.Sin((side+.5f)*Mathf.PI/sides));
                for (int row = 0; row < steps; row++)
                    Quad(rings[row,side],rings[row,next],rings[row+1,next],rings[row+1,side],face);
                if (!closed)
                {
                    Triangle(path(0f),rings[0,next],rings[0,side],color*.85f);
                    Triangle(path(1f),rings[steps,side],rings[steps,next],color);
                }
            }
        }

        internal void TurnedProfile(Vector2[] profile, Vector3 axis, int sides, Color color)
        {
            Quaternion orientation = Quaternion.FromToRotation(Vector3.right,axis);
            Vector3 Point(Vector2 pair,int sector)
            {
                float angle = sector*Mathf.PI*2f/sides;
                return orientation*new Vector3(pair.x,pair.y*Mathf.Cos(angle),pair.y*Mathf.Sin(angle));
            }
            for (int row = 0; row < profile.Length; row++)
            {
                Vector2 a = profile[row], b=profile[(row+1)%profile.Length];
                for (int side = 0; side < sides; side++)
                {
                    float angle = (side+.5f)*Mathf.PI*2f/sides;
                    Color tone = color*(.91f+.08f*Mathf.Cos(angle-.29f));
                    Quad(Point(a,side),Point(a,side+1),Point(b,side+1),Point(b,side),tone);
                }
            }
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

        internal Mesh Create(string name,int smoothVertices = 0)
        {
            Mesh mesh = new Mesh { name = name };
            Write(mesh);
            if (smoothVertices > 0)
            {
                Vector3[] normals = mesh.normals;
                var directions = new Dictionary<Vector3Int,Vector3>();
                Vector3Int SeamKey(int i) => Vector3Int.RoundToInt(vertices[i]*100000f);
                for (int i = 0; i < smoothVertices; i++)
                {
                    Vector3Int key = SeamKey(i);
                    directions.TryGetValue(key,out Vector3 direction);
                    directions[key] = direction+normals[i];
                }
                for (int i = 0; i < smoothVertices; i++)
                    normals[i] = directions[SeamKey(i)].normalized;
                mesh.normals = normals;
            }
            return mesh;
        }
    }
}
