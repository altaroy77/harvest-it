using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WheatHarvest
{
    internal static class FarmLandscape
    {
        private const int TileSpan = 128;
        private static readonly Color Meadow = FarmWorld.Hex(0x778e50);
        private static readonly Color Grass = FarmWorld.Hex(0xa2ad65);
        private static readonly Color Damp = FarmWorld.Hex(0x5e825c);
        private static readonly Color Loam = FarmWorld.Hex(0x967555);
        private static readonly Color[] Outlying =
        {
            FarmWorld.Hex(0xacaa64), FarmWorld.Hex(0xc3aa65), FarmWorld.Hex(0xb9a46c),
            FarmWorld.Hex(0xc8ad6b), FarmWorld.Hex(0x87975a), FarmWorld.Hex(0xa59068),
            FarmWorld.Hex(0x96a063), FarmWorld.Hex(0xb99d5d), FarmWorld.Hex(0x93a269)
        };

        internal static float Height(float x, float z)
        {
            float waterwayX = FarmPlan.HollowX(z);
            float valleyWidth = 12f + 32f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(30f, 200f, z));
            float valley = (x - waterwayX) / valleyWidth;
            float valleyDepth = 1.1f + 5.4f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(20f, 225f, z));
            float north = (z - 338f) / 380f;
            float y = 33f
                + 19.8f * Hill(x, z, -198f, 241f, 215f, 330f)
                + 17.5f * Hill(x, z, -343f, 488f, 270f, 200f)
                + 29.5f * Hill(x, z, 274f, 335f, 251f, 305f)
                + 10f * Hill(x, z, 388f, 599f, 263f, 260f)
                + 36f * Hill(x, z, -669f, 551f, 378f, 335f)
                + 49f * Hill(x, z, -538f, 945f, 494f, 342f)
                + 51f * Hill(x, z, 576f, 1019f, 427f, 354f)
                + 33f * Hill(x, z, 1026f, 489f, 510f, 400f)
                + 18f * Hill(x, z, -413f, -294f, 467f, 320f)
                + 16f * Hill(x, z, 337f, -399f, 390f, 530f)
                - 17f * Hill(x, z, -51f, 693f, 104f, 258f)
                - valleyDepth * Mathf.Exp(-valley * valley - north * north);
            float comb = Mathf.Sin((x * .91f + z * .68f) * .023f + 1.1f)
                * Mathf.Sin((x * .35f - z * .71f) * .027f + .86f);
            float drift = (.45f - Mathf.PerlinNoise(x * .0108f + 3.18f, z * .0108f + 21.67f)) * 2.1f;
            return y + comb * .62f + drift;
        }

        private static float Hill(float x, float z, float cx, float cz, float width, float depth)
        {
            x = (x - cx) / width;
            z = (z - cz) / depth;
            return Mathf.Exp(-x * x - z * z);
        }

        internal static Vector3 OnGround(Vector3 point, float offset = 0f)
        {
            point.y = Height(point.x, point.z) + offset;
            return point;
        }

        internal static void BuildGround(Transform parent, CropCoverage coverage)
        {
            Texture2D detail = Resources.Load<Texture2D>("FarmMaterials/GroundDetail");
            Material landscape = new Material(Resources.Load<Shader>("FarmGround"));
            landscape.SetTexture("_GroundDetail", detail);
            coverage.Bind(landscape);
            for (int z = -9; z < 14; z++)
            for (int x = -12; x < 12; x++)
                Tile(parent, landscape, x, z);

            Material road = new Material(Resources.Load<Shader>("FarmLane"));
            road.SetTexture("_GroundDetail", detail);
            for (int i = 0; i < FarmPlan.Lanes.Length; i++)
                Road(parent, road, FarmPlan.Lanes[i], i);
        }

        private static int Step(int x, int z)
        {
            if (x >= -4 && x < 4 && z >= -2 && z < 6)
                return 2;
            if (x >= -7 && x < 7 && z >= -4 && z < 10)
                return 8;
            return 16;
        }

        private static void Tile(Transform parent, Material material, int tileX, int tileZ)
        {
            int step = Step(tileX, tileZ);
            int size = TileSpan / step + 1;
            int x0 = tileX * TileSpan, z0 = tileZ * TileSpan;
            Vector3[] vertices = new Vector3[size * size];
            Color32[] colors = new Color32[vertices.Length];
            Vector2[] surface = new Vector2[vertices.Length];
            int[] indices = new int[(size - 1) * (size - 1) * 6];
            int k = 0;
            int west = Step(tileX - 1, tileZ), east = Step(tileX + 1, tileZ);
            int south = Step(tileX, tileZ - 1), north = Step(tileX, tileZ + 1);
            FieldSlice[] slices = new FieldSlice[FarmPlan.Plots.Length + FarmPlan.OuterParcels.Length];
            for (int row = 0; row < size; row++)
            {
                float z = z0 + row * step;
                Slices(slices, z);
                float hollow = FarmPlan.HollowX(z);
                for (int column = 0; column < size; column++)
                {
                    int i = row * size + column;
                    float x = x0 + column * step;
                    float y = Height(x, z);
                    int verticalEdge = column == 0 ? west : column == size - 1 ? east : step;
                    int horizontalEdge = row == 0 ? south : row == size - 1 ? north : step;
                    if (verticalEdge > step)
                        y = Stitched(x, z, verticalEdge, false);
                    if (horizontalEdge > step)
                        y = Stitched(x, z, horizontalEdge, true);
                    vertices[i] = new Vector3(x, y, z);
                    colors[i] = SurfaceAt(x, z, hollow, slices, out surface[i]);
                    if (column == size - 1 || row == size - 1)
                        continue;
                    indices[k++] = i;
                    indices[k++] = i + size;
                    indices[k++] = i + 1;
                    indices[k++] = i + 1;
                    indices[k++] = i + size;
                    indices[k++] = i + size + 1;
                }
            }
            Mesh mesh = new Mesh
            {
                name = $"Terrain {tileX}, {tileZ}",
                vertices = vertices,
                colors32 = colors,
                uv = surface,
                triangles = indices
            };
            mesh.RecalculateNormals();
            Vector3[] normals = mesh.normals;
            for (int i = 0; i < vertices.Length; i++)
            {
                if (i % size != 0 && i % size != size - 1 && i / size != 0 && i / size != size - 1)
                    continue;
                Vector3 p = vertices[i];
                normals[i] = new Vector3(Height(p.x - 1f, p.z) - Height(p.x + 1f, p.z),
                    2f, Height(p.x, p.z - 1f) - Height(p.x, p.z + 1f)).normalized;
            }
            mesh.normals = normals;
            Attach(parent, mesh.name, mesh, material, step == 2);
        }

        private static float Stitched(float x, float z, int span, bool alongX)
        {
            float axis = alongX ? x : z;
            float low = Mathf.Floor(axis / span) * span;
            float t = (axis - low) / span;
            return alongX ? Mathf.Lerp(Height(low, z), Height(low + span, z), t)
                : Mathf.Lerp(Height(x, low), Height(x, low + span), t);
        }

        private struct FieldSlice
        {
            internal float left, right, angle;
            internal bool valid;
        }

        private static void Slices(FieldSlice[] slices, float z)
        {
            int count = FarmPlan.Plots.Length;
            for (int i = 0; i < slices.Length; i++)
            {
                FarmPlan.Parcel parcel = i < count ? FarmPlan.Plots[i] : FarmPlan.OuterParcels[i - count];
                slices[i].valid = z >= parcel.Min.y && z <= parcel.Max.y
                    && parcel.Scanline(z, out slices[i].left, out slices[i].right);
                slices[i].angle = parcel.RowAngle / 90f * .5f + .5f;
            }
        }

        private static Color SurfaceAt(float x, float z, float drainage, FieldSlice[] fields, out Vector2 layers)
        {
            float moisture = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 37f, Mathf.Abs(x - drainage)));
            moisture *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(35f, 139f, z));
            Color grass = Color.Lerp(Meadow, Grass, Mathf.PerlinNoise(x * .0138f + 64f, z * .0155f + 31f));
            grass = Color.Lerp(grass, Damp, moisture * .67f);
            Vector2 point = new Vector2(x, z);
            float barnYard = Yard(point, new Vector2(FarmPlan.Barn.x + 2, FarmPlan.Barn.z + 1), 15f, 12f);
            float bakeYard = Yard(point, new Vector2(FarmPlan.Bakery.x, FarmPlan.Bakery.z - 2), 14f, 10f);
            float millYard = Yard(point, new Vector2(FarmPlan.Mill.x - 1, FarmPlan.Mill.z), 12f, 10f);
            float pad = Mathf.Max(barnYard, bakeYard, millYard);
            Color tint = Color.Lerp(grass, FarmWorld.Hex(0xa8936c), pad * .86f);
            layers = new Vector2(0f, .5f);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldSlice field = fields[i];
                if (!field.valid)
                    continue;
                float distance = Mathf.Min(x - field.left, field.right - x);
                float border = i < 2 ? 3.8f : 14f;
                if (distance < -border)
                    continue;
                float amount = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-border, border, distance));
                if (amount <= layers.x)
                    continue;
                Color earth = i < 2 ? Loam : Outlying[i - 2];
                float soil = .95f + .10f * Mathf.PerlinNoise(x * .026f + 29f, z * .029f + 58f);
                tint = Color.Lerp(grass, earth * soil, amount);
                layers = new Vector2(amount, field.angle);
            }
            tint.a = pad;
            return tint;
        }

        private static float Yard(Vector2 p, Vector2 center, float width, float depth)
        {
            p -= center;
            float radius = Mathf.Sqrt(p.x * p.x / (width * width) + p.y * p.y / (depth * depth));
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.48f, 1.0f, radius));
        }

        private static void Road(Transform parent, Material material, FarmPlan.Lane lane, int order)
        {
            List<Vector2> points = new List<Vector2>();
            Vector2[] controls = lane.Knots;
            for (int i = 0; i < controls.Length - 1; i++)
            {
                Vector2 a = controls[Mathf.Max(0, i - 1)], b = controls[i];
                Vector2 c = controls[i + 1], d = controls[Mathf.Min(controls.Length - 1, i + 2)];
                int divisions = Mathf.CeilToInt(Vector2.Distance(b, c) / 1.22f);
                for (int j = 0; j < divisions; j++)
                    points.Add(FarmPlan.Catmull(a, b, c, d, j / (float)divisions));
            }
            points.Add(controls[controls.Length - 1]);
            const int strips = 10;
            int across = strips + 1;
            Vector3[] vertices = new Vector3[points.Count * across];
            Vector2[] uv = new Vector2[vertices.Length];
            Vector2[] variation = new Vector2[vertices.Length];
            int[] indices = new int[(points.Count - 1) * strips * 6];
            float along = 0f;
            int k = 0;
            for (int i = 0; i < points.Count; i++)
            {
                if (i > 0)
                    along += Vector2.Distance(points[i - 1], points[i]);
                Vector2 path = (points[Mathf.Min(i + 1, points.Count - 1)] - points[Mathf.Max(0, i - 1)]).normalized;
                Vector2 left = new Vector2(-path.y, path.x);
                float end = Mathf.SmoothStep(0f, 1f, Mathf.Min(i, points.Count - 1 - i) / 7f);
                for (int w = 0; w <= strips; w++)
                {
                    int index = i * across + w;
                    float side = w / (float)strips * 2f - 1f;
                    float width = lane.Width * (1f + .09f * Mathf.Sin(along * .031f + order));
                    Vector2 point = points[i] + left * side * width;
                    vertices[index] = OnGround(new Vector3(point.x, 0f, point.y), .028f + order * .003f);
                    uv[index] = new Vector2(side, along);
                    variation[index] = new Vector2(end, order == 0 ? 1f : .52f);
                    if (i == points.Count - 1 || w == strips)
                        continue;
                    indices[k++] = index;
                    indices[k++] = index + 1;
                    indices[k++] = index + across;
                    indices[k++] = index + 1;
                    indices[k++] = index + across + 1;
                    indices[k++] = index + across;
                }
            }
            Mesh mesh = new Mesh { name = $"Farm lane {order}", vertices = vertices,
                uv = uv, uv2 = variation, triangles = indices };
            mesh.RecalculateNormals();
            Attach(parent, mesh.name, mesh, material);
        }

        internal static float DistanceToRoad(Vector2 point)
        {
            float distance = float.PositiveInfinity;
            foreach (FarmPlan.Lane lane in FarmPlan.Lanes)
            for (int i = 1; i < lane.Knots.Length; i++)
                distance = Mathf.Min(distance, FarmPlan.SegmentDistanceSquared(point, lane.Knots[i - 1], lane.Knots[i]));
            return Mathf.Sqrt(distance);
        }

        private static void Attach(Transform parent, string name, Mesh mesh, Material material, bool collision = false)
        {
            GameObject ground = new GameObject(name);
            ground.transform.SetParent(parent, false);
            ground.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = ground.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (collision)
                ground.AddComponent<MeshCollider>().sharedMesh = mesh;
        }
    }
}
