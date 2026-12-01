using System.Collections.Generic;
using UnityEngine;

namespace WheatHarvest
{
    internal sealed class WheatCanopy
    {
        internal const int Varieties = 3;
        private readonly Mesh[,] stand = new Mesh[3, Varieties];
        private readonly Mesh[] fallen = new Mesh[Varieties];
        private readonly Material[] finishes = new Material[3];
        private readonly Texture2D ears;

        internal WheatCanopy()
        {
            ears = WheatGrainAtlas.Create();
            Material prototype = Resources.Load<Material>("WheatCanopyMaterial");
            finishes[0] = Finish(prototype, new Color(1f, 1f, 1f));
            finishes[1] = Finish(prototype, new Color(1.04f, .95f, .82f));
            finishes[2] = Finish(prototype, new Color(.92f, .99f, .72f));
            for (int detail = 0; detail < stand.GetLength(0); detail++)
            for (int variant = 0; variant < Varieties; variant++)
                stand[detail, variant] = MakeStand(detail, variant);
            for (int variant = 0; variant < Varieties; variant++)
                fallen[variant] = MakeFallen(variant);
        }

        internal Material Finish(int field, bool open) => finishes[open ? field : 2];
        internal Mesh Stand(int detail, int variety) => stand[detail, variety];
        internal Mesh Fallen(int variety) => fallen[variety];

        internal Mesh Bundle()
        {
            Draft mesh = new Draft();
            Color straw = FarmWorld.Hex(0xc8a564);
            for (int i = 0; i < 53; i++)
            {
                float angle = i * 2.399963f;
                Vector3 side = new Vector3(Mathf.Cos(angle),0f,Mathf.Sin(angle));
                Vector3 across = Vector3.Cross(Vector3.up,side);
                float spread = Mathf.Sqrt((i + .5f) / 53f);
                Vector3 root = side * spread * .079f + Vector3.down * (.37f + WheatField.Noise(i,230)*.072f);
                Vector3 head = side * spread * (.12f + WheatField.Noise(i,232)*.105f)
                    + Vector3.up * (.15f + WheatField.Noise(i,233)*.21f);
                Color tint = Color.Lerp(straw,FarmWorld.Hex(0xb5904d),WheatField.Noise(i,234)*.7f);
                mesh.Stem(root,head,across,.0027f,tint,0f,0f);
                mesh.Stem(root,head,side,.0024f,tint*.91f,0f,0f);
                Vector3 axis = Vector3.up * (.115f + WheatField.Noise(i,235)*.075f) + side*.036f;
                mesh.Ear(head,axis,across*.065f,Color.white*.92f,i & 1,0f);
                mesh.Ear(head,axis,side*.055f,Color.white*.88f,i & 1,0f);
            }
            return mesh.Build("A bundle of ripe wheat");
        }

        internal Mesh[] BarrowLoads()
        {
            var layers = new (Vector3 Center, float Length, float Heading, float Spread, int Stalks)[]
            {
                (new Vector3(-.098f,.415f,-.130f), .47f, 10f, .107f, 36),
                (new Vector3( .105f,.448f,-.092f), .54f, 164f, .106f, 41),
                (new Vector3( .009f,.484f, .142f), .53f, 81f, .124f, 45),
                (new Vector3(-.005f,.531f,-.178f), .58f, -91f, .132f, 50),
                (new Vector3( .013f,.587f, .051f), .65f, 21f, .184f, 55),
                (new Vector3(-.013f,.651f, .018f), .68f, -53f, .188f, 61)
            };
            Mesh[] loads = new Mesh[layers.Length];
            Draft mesh = new Draft();
            for (int i = 0; i < layers.Length; i++)
            {
                var layer = layers[i];
                LayBarrowWheat(mesh, layer.Center, layer.Length, layer.Heading, layer.Spread, layer.Stalks, i * 173);
                loads[i] = mesh.Build($"Barrow wheat - {i + 1} piles");
            }
            return loads;
        }

        private static void LayBarrowWheat(Draft mesh, Vector3 center, float length, float heading,
            float spread, int stalks, int seed)
        {
            Color straw = FarmWorld.Hex(0xd0ad63), dry = FarmWorld.Hex(0xa98245);
            Vector3 row = Quaternion.Euler(0f,heading,0f) * Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up,row);
            for (int i = 0; i < stalks; i++)
            {
                int key = seed + i;
                float ring = Mathf.Sqrt((i + .5f) / stalks);
                float angle = i * 2.399963f;
                Vector3 middle = center + side * (ring * Mathf.Cos(angle) * spread)
                    + row * (ring * Mathf.Sin(angle) * .067f)
                    + Vector3.up * ((WheatField.Noise(key,241) - .5f) * .065f);
                float twist = (WheatField.Noise(key,242) - .5f) * 60f;
                Vector3 lean = Quaternion.Euler(0f,twist,0f) * (i % 4 == 0 ? -row : row);
                Vector3 across = Vector3.Cross(Vector3.up,lean);
                float stalk = length * Mathf.Lerp(.68f,1.05f,WheatField.Noise(key,243));
                Vector3 root = middle - lean * (stalk * .52f) - Vector3.up * .016f;
                Vector3 neck = middle + lean * (stalk * .28f) + Vector3.up * (.013f + WheatField.Noise(key,244) * .043f);
                Vector3 ear = lean * (stalk * .24f) + Vector3.up * .022f;
                Color tone = Color.Lerp(straw,dry,WheatField.Noise(key,245) * .64f);
                float grain = Mathf.Lerp(.84f,1.02f,WheatField.Noise(key,246));
                mesh.Stem(root,neck,across,.0030f,tone,0f,0f);
                mesh.Stem(root,neck,Vector3.up,.0027f,tone*.94f,0f,0f);
                if (i % 3 != 0)
                {
                    Vector3 joint = Vector3.Lerp(root,neck,.38f);
                    Vector3 blade = lean * (stalk * .34f) + across * ((i & 1) == 0 ? -.040f : .042f);
                    mesh.Stem(joint,joint+blade+Vector3.up*.025f,across,.0065f,tone*1.10f,0f,0f);
                }
                mesh.Ear(neck,ear,across*.054f,Color.white*grain,key & 1,0f);
                mesh.Ear(neck,ear,Vector3.up*.039f,Color.white*(grain*.92f),key & 1,0f);
            }
        }

        private Material Finish(Material prototype, Color color)
        {
            Material material = new Material(prototype);
            material.SetTexture("_Ears", ears);
            material.SetColor("_CropTint", color);
            return material;
        }

        internal void Dispose()
        {
            foreach (Mesh mesh in stand)
                Object.Destroy(mesh);
            foreach (Mesh mesh in fallen)
                Object.Destroy(mesh);
            foreach (Material material in finishes)
                Object.Destroy(material);
            Object.Destroy(ears);
        }

        private static Mesh MakeStand(int detail, int variant)
        {
            Draft mesh = new Draft();
            int columns = detail == 0 ? 3 : detail == 1 ? 5 : 6;
            int rows = detail == 0 ? 3 : 5;
            for (int z = 0; z < rows; z++)
            for (int x = 0; x < columns; x++)
            {
                int key = variant * 407 + z * columns + x;
                float u = (x + .5f + (WheatField.Noise(key, 183) - .5f) * 1.39f) / columns - .5f;
                float v = (z + .5f + (WheatField.Noise(key, 184) - .5f) * 1.39f) / rows - .5f;
                float angle = WheatField.Noise(key, 185) * Mathf.PI * 2f;
                Vector3 lean = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 across = Vector3.Cross(Vector3.up, lean);
                float length = .69f + WheatField.Noise(key, 186) * .44f;
                float stem = .0038f + WheatField.Noise(key, 187) * .0017f;
                Vector3 a = new Vector3(u * .53f, -.059f, v * .53f);
                Vector3 b = new Vector3(u * .53f, length, v * .53f) + lean * (.024f + WheatField.Noise(key, 188) * .094f);
                Vector3 mid = Vector3.Lerp(a, b, .59f) - lean * .015f;
                Color straw = Color.Lerp(FarmWorld.Hex(0xc0914a), FarmWorld.Hex(0xd4b36b), WheatField.Noise(key, 189));

                if (detail == 2)
                {
                    mesh.Stem(a, mid, across, stem, straw, 0f, .43f);
                    mesh.Stem(mid, b, across, stem * .74f, straw, .43f, .83f);
                    mesh.Stem(a, b, lean, stem * .8f, straw * .90f, 0f, .83f);
                }
                else
                    mesh.Stem(a, b, across, stem * (detail == 0 ? 1.48f : 1.12f), straw, 0f, .83f);

                if (detail != 0 || (key & 1) == 0)
                {
                    float leafHeight = .41f + WheatField.Noise(key, 194) * .26f;
                    mesh.Leaf(Vector3.Lerp(a, b, leafHeight), lean, across, length, straw, key, detail);
                }

                int atlas = (key + variant) % 2;
                float earLength = .167f + WheatField.Noise(key, 190) * .055f;
                float width = .070f + WheatField.Noise(key, 191) * .018f;
                float amber = .91f + WheatField.Noise(key, 192) * .12f;
                Color grain = new Color(amber, amber, amber, 1f);
                Vector3 axis = Vector3.up * earLength + lean * (.022f + WheatField.Noise(key, 193) * .051f);
                if (detail == 0)
                {
                    Color distant = FarmWorld.Hex(0xd6ac60) * amber;
                    mesh.DistantEar(b, axis * .67f, across * width * .40f, distant);
                    mesh.DistantEar(b, axis * .67f, lean * width * .34f, distant * .94f);
                }
                else
                {
                    mesh.Ear(b, axis, across * width, grain, atlas);
                    mesh.Ear(b + lean * .0008f, axis, lean * width * .88f, grain * .94f, atlas);
                }
            }
            return mesh.Build("Wheat cluster " + detail + " / " + variant);
        }

        private static Mesh MakeFallen(int variety)
        {
            Draft mesh = new Draft();
            Color straw = FarmWorld.Hex(0xd0ad63);
            for (int i = 0; i < 30; i++)
            {
                int key = variety * 311 + i;
                float angle = .62f + variety * 1.31f + (WheatField.Noise(key, 201) - .5f) * .94f;
                Vector3 lean = new Vector3(Mathf.Cos(angle), .024f, Mathf.Sin(angle));
                Vector3 across = Vector3.Cross(Vector3.up, lean);
                Vector3 center = new Vector3((WheatField.Noise(key, 202) - .5f) * .41f,
                    .073f + WheatField.Noise(key, 203) * .137f, (WheatField.Noise(key, 204) - .5f) * .44f);
                float length = .32f + WheatField.Noise(key, 205) * .26f;
                Vector3 end = center + lean * length;
                Color tone = straw * (.86f + WheatField.Noise(key, 206) * .18f);
                mesh.Stem(center - lean * length, end, across, .0065f, tone, 0f, 0f);
                mesh.Ear(end, lean * .235f, across * .083f, Color.white, key & 1, 0f);
            }
            return mesh.Build("Fallen wheat " + variety);
        }

        private sealed class Draft
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Color32> colors = new List<Color32>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<Vector2> deformation = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();

            private void Add(Vector3 position, Color color, float wind, float ear, Vector2 sample = default)
            {
                vertices.Add(position);
                colors.Add(color);
                uv.Add(sample);
                deformation.Add(new Vector2(wind, ear));
            }

            private void FinishQuad(int first)
            {
                triangles.Add(first);
                triangles.Add(first + 1);
                triangles.Add(first + 2);
                triangles.Add(first);
                triangles.Add(first + 2);
                triangles.Add(first + 3);
            }

            internal void Stem(Vector3 a, Vector3 b, Vector3 across, float width, Color tint, float low, float high)
            {
                int index = vertices.Count;
                float shade = low == 0f ? .78f : .93f;
                Add(a - across * width, tint * shade, low, 0f);
                Add(a + across * width, tint * (shade * .92f), low, 0f);
                Add(b + across * width * .67f, tint, high, 0f);
                Add(b - across * width * .67f, tint * .91f, high, 0f);
                FinishQuad(index);
            }

            internal void Leaf(Vector3 origin, Vector3 lean, Vector3 across, float height, Color straw, int key, int detail)
            {
                float sign = (key & 2) == 0 ? 1f : -1f;
                Vector3 line = lean * sign * (.13f + WheatField.Noise(key, 195) * .17f);
                float curl = .071f + height * .062f;
                Vector3 width = across * (.0077f + WheatField.Noise(key, 196) * .006f);
                Color leaf = Color.Lerp(straw, FarmWorld.Hex(0x989357), .17f + WheatField.Noise(key, 197) * .45f);
                int segments = detail == 2 ? 4 : 2;
                Vector3 Point(float t) =>
                    origin + line * t + Vector3.up * (t * curl + Mathf.Sin(t * Mathf.PI) * curl * .49f);
                float Taper(float t) => (.24f + .76f * Mathf.Sin(Mathf.PI * t)) * (1f - t * .98f);
                for (int i = 0; i < segments; i++)
                {
                    float a = i / (float)segments, b = (i + 1f) / segments;
                    Vector3 lower = Point(a), upper = Point(b);
                    Vector3 lowerWidth = width * Taper(a), upperWidth = width * Taper(b);
                    float windA = Mathf.Lerp(.43f, .67f, a), windB = Mathf.Lerp(.43f, .67f, b);
                    int index = vertices.Count;
                    Add(lower - lowerWidth, leaf * .82f, windA, 0f);
                    Add(lower + lowerWidth, leaf * 1.05f, windA, 0f);
                    Add(upper + upperWidth, leaf * 1.07f, windB, 0f);
                    Add(upper - upperWidth, leaf * .92f, windB, 0f);
                    FinishQuad(index);
                }
            }

            internal void Ear(Vector3 basePoint, Vector3 axis, Vector3 width, Color tint, int atlas, float wind = 1f)
            {
                int first = vertices.Count;
                Vector3 left = basePoint - width * .5f, right = basePoint + width * .5f;
                Add(left, tint, .83f * wind, 1f, WheatGrainAtlas.UV(atlas, 0f, 0f));
                Add(right, tint, .83f * wind, 1f, WheatGrainAtlas.UV(atlas, 1f, 0f));
                Add(right + axis, tint, wind, 1f, WheatGrainAtlas.UV(atlas, 1f, 1f));
                Add(left + axis, tint, wind, 1f, WheatGrainAtlas.UV(atlas, 0f, 1f));
                FinishQuad(first);
            }

            internal void DistantEar(Vector3 start, Vector3 axis, Vector3 width, Color tone)
            {
                int first = vertices.Count;
                Vector3 middle = start + axis * .60f;
                Vector3 shoulder = start + axis * .21f;
                Add(start - width * .24f, tone * .89f, .83f, 0f);
                Add(start + width * .24f, tone * .95f, .83f, 0f);
                Add(shoulder + width * .61f, tone, .87f, 0f);
                Add(shoulder - width * .61f, tone * 1.05f, .87f, 0f);
                Add(middle + width * .54f, tone, .94f, 0f);
                Add(middle - width * .54f, tone * 1.05f, .94f, 0f);
                Add(start + axis, tone * 1.08f, 1f, 0f);
                FinishQuad(first);
                triangles.Add(first + 3);
                triangles.Add(first + 2);
                triangles.Add(first + 4);
                triangles.Add(first + 3);
                triangles.Add(first + 4);
                triangles.Add(first + 5);
                triangles.Add(first + 5);
                triangles.Add(first + 4);
                triangles.Add(first + 6);
            }

            internal Mesh Build(string name)
            {
                Mesh mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetUVs(0, uv);
                mesh.SetUVs(1, deformation);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
