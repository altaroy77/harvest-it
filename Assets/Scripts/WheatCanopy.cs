using System.Collections.Generic;
using UnityEngine;

namespace WheatHarvest
{
    internal sealed class WheatCanopy
    {
        internal const int Varieties = 3;
        private readonly Mesh[,] stand = new Mesh[3, Varieties];
        private readonly Mesh[,] fallen = new Mesh[2, Varieties];
        private readonly Material[] finishes = new Material[3];
        private readonly Texture2D ears;
        internal Mesh[] Armfuls { get; }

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
            for (int detail = 0; detail < fallen.GetLength(0); detail++)
            for (int variant = 0; variant < Varieties; variant++)
                fallen[detail, variant] = MakePile(variant, new Vector3(.35f,.131f,.36f), detail != 0);
            Armfuls = MakeArmfuls();
        }

        internal Material Finish(int field, bool open) => finishes[open ? field : 2];
        internal Mesh Stand(int detail, int variety) => stand[detail, variety];
        internal Mesh Fallen(int detail, int variety) => fallen[detail == 0 ? 0 : 1, variety];
        internal Mesh StoragePile() => MakePile(7, new Vector3(.326f,.233f,.351f), true);

        internal Mesh Bundle()
        {
            Draft mesh = new Draft();
            const int stalks = 82;
            for (int i = 0; i < stalks; i++)
            {
                float angle = i * 2.399963f;
                Vector3 side = new Vector3(Mathf.Cos(angle),0f,Mathf.Sin(angle));
                float spread = Mathf.Sqrt((i + .5f) / stalks);
                Vector3 root = side * spread * .083f + Vector3.down * (.36f + WheatField.Noise(i,230)*.078f);
                Vector3 gathered = side * spread * .051f + Vector3.down * .127f;
                Vector3 head = side * spread * (.16f + WheatField.Noise(i,232)*.105f)
                    + Vector3.up * (.093f + WheatField.Noise(i,233)*.272f - spread*.035f);
                Vector3 axis = Vector3.up * (.127f + WheatField.Noise(i,235)*.081f)
                    + side*(.025f + spread*.08f);
                AddBundleStalk(mesh,i,root,gathered,head,side,axis,.083f);
            }
            return mesh.Build("A bundle of ripe wheat");
        }

        private static Mesh[] MakeArmfuls()
        {
            const int stalksPerUnit = 5;
            var armful = new Draft();
            var stages = new Mesh[FarmState.MaxHandCapacity];
            for (int unit = 0; unit < stages.Length; unit++)
            {
                float ring = Mathf.Sqrt((unit + .5f) / stages.Length);
                float angle = unit * 2.399963f + .41f;
                var radial = new Vector3(Mathf.Cos(angle),0f,Mathf.Sin(angle));
                for (int i = 0; i < stalksPerUnit; i++)
                {
                    int key = unit * stalksPerUnit + i;
                    float turn = key * 2.399963f;
                    var side = new Vector3(Mathf.Cos(turn),0f,Mathf.Sin(turn));
                    Vector3 grip = radial * (ring*.097f) + side * (.008f + WheatField.Noise(key,261)*.021f);
                    Vector3 root = grip*1.16f + Vector3.down * (.294f + WheatField.Noise(key,262)*.082f);
                    Vector3 gathered = grip + Vector3.down * .112f;
                    Vector3 head = new Vector3(radial.x*.267f,0f,radial.z*.201f)*ring
                        + side * (.025f + WheatField.Noise(key,263)*.065f)
                        + Vector3.up * (.104f + WheatField.Noise(key,264)*.216f - ring*.046f);
                    Vector3 axis = Vector3.up * (.134f + WheatField.Noise(key,265)*.054f)
                        + radial*(ring*.053f) + side*.026f;
                    AddBundleStalk(armful,key,root,gathered,head,side,axis,.075f);
                }
                // Every larger load retains the existing stalks in place and adds a new group.
                stages[unit] = armful.Build($"Carried wheat, {unit + 1} units");
            }
            return stages;
        }

        private static void AddBundleStalk(Draft mesh,int key,Vector3 root,Vector3 gathered,Vector3 head,
            Vector3 side,Vector3 axis,float earWidth)
        {
            Vector3 across = Vector3.Cross(Vector3.up,side);
            Color tint = Color.Lerp(FarmWorld.Hex(0xc8a564),FarmWorld.Hex(0xb5904d),WheatField.Noise(key,234)*.7f);
            mesh.Stem(root,gathered,across,.0029f,tint,0f,0f);
            mesh.Stem(gathered,head,across,.00265f,tint,0f,0f);
            mesh.Stem(gathered,head,side,.0024f,tint*.91f,0f,0f);
            if (key % 3 != 0)
                mesh.Leaf(Vector3.Lerp(gathered,head,.34f),side,across,.39f,tint,key+311,2,.56f,0f);
            mesh.EarPair(head,axis,across,side,earWidth,key & 1,0f,
                Mathf.Lerp(.83f,1f,WheatField.Noise(key,236)));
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
            Vector3[] mounds =
            {
                new Vector3(.096f,.078f,.199f), new Vector3(.105f,.105f,.221f),
                new Vector3(.118f,.093f,.214f), new Vector3(.137f,.106f,.233f),
                new Vector3(.162f,.121f,.261f), new Vector3(.174f,.109f,.257f)
            };
            Draft mesh = new Draft();
            for (int i = 0; i < layers.Length; i++)
            {
                var layer = layers[i];
                Vector3 bottom = layer.Center - Vector3.up * (i < 2 ? .043f : .063f);
                mesh.PackedMat(bottom,mounds[i],layer.Heading,i*173,14);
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
                mesh.EarPair(neck,ear,across,Vector3.up,.061f,key & 1,0f,grain);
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
            foreach (Mesh mesh in Armfuls)
                Object.Destroy(mesh);
            foreach (Material material in finishes)
                Object.Destroy(material);
            Object.Destroy(ears);
        }

        private static Mesh MakeStand(int detail, int variant)
        {
            Draft mesh = new Draft();
            int columns = detail == 0 ? 3 : detail == 1 ? 5 : 6;
            int rows = detail == 0 ? 3 : detail == 1 ? 5 : 6;
            for (int z = 0; z < rows; z++)
            for (int x = 0; x < columns; x++)
            {
                int key = variant * 407 + z * columns + x;
                float u = (x + .5f + (WheatField.Noise(key, 183) - .5f) * 1.39f) / columns - .5f;
                float v = (z + .5f + (WheatField.Noise(key, 184) - .5f) * 1.39f) / rows - .5f;
                float angle = WheatField.Noise(key, 185) * Mathf.PI * 2f;
                Vector3 lean = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 across = Vector3.Cross(Vector3.up, lean);
                float length = .65f + WheatField.Noise(key, 186) * .48f;
                float stem = .0038f + WheatField.Noise(key, 187) * .0017f;
                Vector3 a = new Vector3(u * .53f, -.059f, v * .53f);
                Vector3 b = new Vector3(u * .53f, length, v * .53f) + lean * (.041f + WheatField.Noise(key, 188) * .129f);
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
                if (detail == 2 && key % 3 != 1)
                    mesh.Leaf(Vector3.Lerp(a, b, .20f + WheatField.Noise(key,193)*.12f),
                        -lean, across, length*.73f, straw*.88f, key+177, 1, .77f);

                int atlas = (key + variant) % 2;
                float earLength = .183f + WheatField.Noise(key, 190) * .061f;
                float width = .079f + WheatField.Noise(key, 191) * .021f;
                float amber = .91f + WheatField.Noise(key, 192) * .12f;
                Vector3 axis = Vector3.up * earLength + lean * (.022f + WheatField.Noise(key, 193) * .051f);
                mesh.EarPair(b,axis,across,lean,width*(detail==0?1.12f:1f),atlas,1f,amber);
            }
            return mesh.Build("Wheat cluster " + detail + " / " + variant);
        }

        private static Mesh MakePile(int variety, Vector3 size, bool detailed)
        {
            Draft mesh = new Draft();
            int seed = variety * 311;
            float direction = .76f + variety * 1.16f;
            mesh.PackedMat(Vector3.zero,size,direction*Mathf.Rad2Deg,seed,detailed?14:8);
            Color straw = FarmWorld.Hex(0xd4ad67);
            int stalks = detailed ? 41 : 13;
            for (int i = 0; i < stalks; i++)
            {
                int key = seed + i;
                float angle = direction + (WheatField.Noise(key,201) - .5f) * 1.57f + (i % 4 == 2 ? Mathf.PI : 0f);
                Vector3 lean = new Vector3(Mathf.Sin(angle),0f,Mathf.Cos(angle));
                Vector3 across = Vector3.Cross(Vector3.up, lean);
                float radius = Mathf.Sqrt((i + .5f) / stalks);
                float spread = i * 2.399963f + direction;
                Vector3 center = new Vector3(Mathf.Cos(spread)*radius*size.x*.82f,
                    size.y*(.38f + (1f-radius*radius)*.57f), Mathf.Sin(spread)*radius*size.z*.82f);
                float length = size.z * (.65f + WheatField.Noise(key,205)*.69f) * (1f-radius*.24f);
                Vector3 root = center - lean*(length*.53f) - Vector3.up*.016f;
                Vector3 neck = center + lean*(length*.35f) + Vector3.up*(.019f + WheatField.Noise(key,206)*.042f);
                Vector3 ear = lean*(length*.31f) + Vector3.up*(.013f + WheatField.Noise(key,207)*.017f);
                Color tone = straw * (.70f + WheatField.Noise(key,208)*.34f);
                mesh.Stem(root,neck,across,.0042f,tone,0f,0f);
                if (detailed && i % 2 == 0)
                    mesh.EarPair(neck,ear,across,Vector3.up,.061f,key & 1,0f,.97f);
                else
                    mesh.Ear(neck,ear,across*.067f,Color.white*.92f,key & 1,0f);
            }
            return mesh.Build($"Pressed wheat pile {variety} / {detailed}");
        }

        private sealed class Draft
        {
            private static readonly Vector2[] StrawProfile =
            {
                new Vector2(.76f,0f), new Vector2(.99f,.19f), new Vector2(.91f,.52f),
                new Vector2(.67f,.83f), new Vector2(.35f,.97f)
            };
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

            internal void Leaf(Vector3 origin, Vector3 lean, Vector3 across, float height, Color straw,
                int key, int detail, float reach = 1f, float wind = 1f)
            {
                float sign = (key & 2) == 0 ? 1f : -1f;
                Vector3 line = lean * sign * (.14f + WheatField.Noise(key, 195) * .18f) * reach;
                float curl = (.076f + height * .071f) * reach;
                Vector3 width = across * (.0079f + WheatField.Noise(key, 196) * .0064f);
                Color leaf = Color.Lerp(straw, FarmWorld.Hex(0x989357), .17f + WheatField.Noise(key, 197) * .45f);
                int segments = detail == 2 ? 3 : 2;
                Vector3 Point(float t) =>
                    origin + line * t + Vector3.up * ((t*.66f + Mathf.Sin(t * Mathf.PI)*.67f) * curl);
                float Taper(float t) => (.24f + .76f * Mathf.Sin(Mathf.PI * t)) * (1f - t * .98f);
                for (int i = 0; i < segments; i++)
                {
                    float a = i / (float)segments, b = (i + 1f) / segments;
                    Vector3 lower = Point(a), upper = Point(b);
                    Vector3 lowerWidth = width * Taper(a), upperWidth = width * Taper(b);
                    float windA = Mathf.Lerp(.43f, .67f, a)*wind, windB = Mathf.Lerp(.43f, .67f, b)*wind;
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

            internal void EarPair(Vector3 root, Vector3 axis, Vector3 first, Vector3 second, float width,
                int atlas, float wind, float tint)
            {
                Ear(root,axis,first*width,Color.white*tint,atlas,wind);
                Ear(root+first*.0008f,axis,second*(width*.85f),Color.white*(tint*.92f),atlas,wind);
            }

            internal void PackedMat(Vector3 bottom, Vector3 size, float yaw, int seed, int sides)
            {
                Quaternion rotation = Quaternion.Euler(0f,yaw,0f);
                int first = vertices.Count;
                for (int level = 0; level < StrawProfile.Length; level++)
                for (int side = 0; side < sides; side++)
                {
                    Vector2 band = StrawProfile[level];
                    float angle = side*Mathf.PI*2f/sides;
                    float edge = .91f + WheatField.Noise(side+seed,227)*.13f;
                    float x = Mathf.Cos(angle)*band.x*edge, z = Mathf.Sin(angle)*band.x*edge;
                    float rise = band.y*(.92f + WheatField.Noise(side+seed,228)*.14f);
                    float light = .63f + band.y*.32f + WheatField.Noise(side+level*37+seed,229)*.105f;
                    Vector2 uv = WheatGrainAtlas.UV(WheatGrainAtlas.StrawSlice,.5f+x*.47f,.5f+z*.43f+rise*.07f);
                    Add(bottom+rotation*new Vector3(x*size.x,rise*size.y,z*size.z),Color.white*light,0f,1f,uv);
                    if (level == 0)
                        continue;
                    int next = (side+1)%sides;
                    int lower = first + (level-1)*sides;
                    int upper = lower+sides;
                    triangles.Add(lower+side);
                    triangles.Add(lower+next);
                    triangles.Add(upper+next);
                    triangles.Add(lower+side);
                    triangles.Add(upper+next);
                    triangles.Add(upper+side);
                }
                int peak = vertices.Count;
                Add(bottom+Vector3.up*size.y,Color.white*.99f,0f,1f,
                    WheatGrainAtlas.UV(WheatGrainAtlas.StrawSlice,.5f,.565f));
                int top = peak-sides;
                for (int side = 0; side < sides; side++)
                {
                    triangles.Add(top+side);
                    triangles.Add(top+(side+1)%sides);
                    triangles.Add(peak);
                }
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
