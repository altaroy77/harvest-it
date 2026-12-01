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
            finishes[1] = Finish(prototype, new Color(1.025f, .967f, .91f));
            finishes[2] = Finish(prototype, new Color(.91f, .98f, .82f));
            for (int detail = 0; detail < stand.GetLength(0); detail++)
            for (int variant = 0; variant < Varieties; variant++)
                stand[detail, variant] = MakeStand(detail, variant);
            for (int detail = 0; detail < fallen.GetLength(0); detail++)
            for (int variant = 0; variant < Varieties; variant++)
            {
                var cut = new Draft();
                SpreadCutStalks(cut,variant,detail==0?13:29,new Vector2(.42f,.29f),detail!=0);
                fallen[detail,variant] = cut.Build($"Laid wheat, variety {variant}, detail {detail}");
            }
            Armfuls = MakeArmfuls();
        }

        internal Material Finish(int field, bool open) => finishes[open ? field : 2];
        internal Mesh Stand(int detail, int variety) => stand[detail, variety];
        internal Mesh Fallen(int detail, int variety) => fallen[detail == 0 ? 0 : 1,variety];

        internal Mesh DroppedWheat()
        {
            var loose = new Draft();
            SpreadCutStalks(loose,4,73,new Vector2(.53f,.52f),true);
            return loose.Build("Loose wheat laid on the floor");
        }

        private static void SpreadCutStalks(Draft mesh,int variety,int stalks,Vector2 extent,bool detailed)
        {
            int seed = variety*347;
            Color pale = FarmWorld.Hex(0xf0cd91), straw = FarmWorld.Hex(0xb59053);
            for (int i=0;i<stalks;i++)
            {
                int key = seed+i;
                float turn = .31f+variety*.24f+(WheatField.Noise(key,271)-.5f)*.96f;
                float sign = i%7==3 ? -1f : 1f;
                Vector3 along = new Vector3(Mathf.Sin(turn),0f,Mathf.Cos(turn))*sign;
                Vector3 across = Vector3.Cross(Vector3.up,along);
                float x = ((i+.5f)/stalks-.5f)*extent.x+(WheatField.Noise(key,272)-.5f)*.070f;
                float z = (WheatField.Noise(key,273)-.5f)*extent.y;
                float rise = .012f+.040f*WheatField.Noise(key,274);
                Vector3 middle = new Vector3(x,rise,z);
                float length = .26f+.21f*WheatField.Noise(key,275);
                Vector3 root = middle-along*(length*.53f)-Vector3.up*(rise*.44f);
                Vector3 neck = middle+along*(length*.39f)+across*((WheatField.Noise(key,276)-.5f)*.077f);
                Vector3 axis = along*(.114f+.061f*WheatField.Noise(key,277))
                    + Vector3.up*(.005f+.015f*WheatField.Noise(key,278));
                Color tint = Color.Lerp(straw,pale,WheatField.Noise(key,279)*.93f);
                float width = .0028f+.0021f*WheatField.Noise(key,280);
                mesh.Stem(root,middle,across,width,tint*.94f,0f,0f);
                mesh.Stem(middle,neck,across,width*.81f,tint,0f,0f);
                mesh.Ear(neck,axis,across*.065f,Color.white*.99f,key&1,0f);
                if (detailed && i%4!=3)
                {
                    Vector3 leaf = middle+along*.129f+across*((WheatField.Noise(key,281)-.5f)*.142f)+Vector3.up*.005f;
                    mesh.Stem(middle,leaf,across,width*1.63f,tint*.91f,0f,0f);
                }
                if (detailed && i%3==0)
                    mesh.Ear(neck+across*.001f,axis,Vector3.up*.025f,Color.white*.89f,key&1,0f);
            }
        }

        internal Mesh[] BarnLoads()
        {
            var layers = new (Vector3 Base, Vector3 Size, float Heading, int Stalks)[]
            {
                (new Vector3(-.12f,.000f,-.104f),new Vector3(.225f,.083f,.302f),   5f,32),
                (new Vector3( .18f,.016f, .073f),new Vector3(.236f,.096f,.271f), -31f,37),
                (new Vector3( .29f,.024f,-.143f),new Vector3(.255f,.103f,.302f),  49f,40),
                (new Vector3(-.26f,.031f, .146f),new Vector3(.243f,.118f,.294f), -19f,41),
                (new Vector3(-.08f,.072f, .010f),new Vector3(.305f,.137f,.326f),  16f,52),
                (new Vector3( .17f,.101f,-.056f),new Vector3(.261f,.142f,.319f), -35f,48),
                (new Vector3(-.17f,.142f, .092f),new Vector3(.257f,.141f,.321f),  37f,48),
                (new Vector3( .04f,.179f, .025f),new Vector3(.277f,.134f,.286f),   3f,57),
                (new Vector3(-.03f,.223f,-.026f),new Vector3(.249f,.124f,.263f), -26f,47),
                (new Vector3( .087f,.270f,.017f),new Vector3(.237f,.112f,.242f),  39f,47)
            };
            Mesh[] loads = new Mesh[layers.Length];
            var pile = new Draft();
            var scale = new Vector3(1.17f,1.18f,1.17f);
            for (int i=0;i<layers.Length;i++)
            {
                var layer = layers[i];
                AddPileLayer(pile,Vector3.Scale(layer.Base,scale),Vector3.Scale(layer.Size,scale),
                    layer.Heading,layer.Stalks,919+i*173,true);
                loads[i] = pile.Build($"Barn wheat, load {i+1}");
            }
            return loads;
        }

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
            var layers = new (Vector3 Base, Vector3 Size, float Heading, int Stalks)[]
            {
                (new Vector3(-.094f,.372f,-.126f),new Vector3(.109f,.078f,.199f),  10f,30),
                (new Vector3( .103f,.405f,-.090f),new Vector3(.110f,.093f,.216f), 164f,34),
                (new Vector3( .006f,.421f, .136f),new Vector3(.120f,.086f,.198f),  81f,36),
                (new Vector3(-.003f,.468f,-.161f),new Vector3(.145f,.101f,.205f), -77f,40),
                (new Vector3( .014f,.524f, .060f),new Vector3(.166f,.096f,.233f),  21f,45),
                (new Vector3(-.012f,.588f, .021f),new Vector3(.162f,.088f,.244f), -49f,49)
            };
            Mesh[] loads = new Mesh[layers.Length];
            Draft mesh = new Draft();
            for (int i = 0; i < layers.Length; i++)
            {
                var layer = layers[i];
                AddPileLayer(mesh,layer.Base,layer.Size,layer.Heading,layer.Stalks,i*173,true);
                loads[i] = mesh.Build($"Barrow wheat - {i + 1} piles");
            }
            return loads;
        }

        private static void AddPileLayer(Draft mesh,Vector3 bottom,Vector3 size,float heading,int stalks,int seed,bool detailed)
        {
            mesh.PackedMat(bottom,size,heading,seed,detailed?14:8);
            Quaternion turn = Quaternion.Euler(0,heading,0);
            Vector3 across = turn * Vector3.right, forward = turn * Vector3.forward;
            Color pale = FarmWorld.Hex(0xefcf93), amber = FarmWorld.Hex(0xad8548);
            for (int i = 0; i < stalks; i++)
            {
                int key = i + seed;
                float band = (i+.5f)/stalks*2f-1f + (WheatField.Noise(key,241)-.5f)*.38f;
                float bulge = 1f - .51f*Mathf.Min(1f,band*band);
                float along = (WheatField.Noise(key,242)-.5f)*.64f*size.z;
                float reach = .65f + .47f*WheatField.Noise(key,243);
                float sweep = (WheatField.Noise(key,244)-.5f)*.58f;
                float height = bulge * (.87f+.26f*WheatField.Noise(key,245));
                bool reverse = i % 8 == 4;
                float sign = reverse ? -1f : 1f;
                Vector3 root = bottom+turn*new Vector3((band*.58f-sweep*.43f)*size.x,
                    size.y*(.25f+height*.18f),along-sign*size.z*reach);
                Vector3 middle = bottom+turn*new Vector3((band*.82f+sweep*.14f)*size.x,size.y*height,along);
                Vector3 neck = bottom+turn*new Vector3((band*1.02f+sweep*.44f)*size.x,
                    size.y*(height*.64f + .17f),along+sign*size.z*reach*.72f);
                Vector3 axis = forward*(sign*(.095f+.050f*WheatField.Noise(key,246)))
                    + across*(sweep*.077f + band*.029f)
                    + Vector3.up*(.008f+.054f*WheatField.Noise(key,247));
                Color tint = Color.Lerp(amber,pale,.28f+.70f*WheatField.Noise(key,248));
                float width = .0024f+.0013f*WheatField.Noise(key,249);
                mesh.Stem(root,middle,across,width,tint*.92f,0f,0f);
                mesh.Stem(middle,neck,across,width*.81f,tint,0f,0f);
                if (detailed)
                {
                    mesh.Stem(root,middle,Vector3.up,width*.91f,tint*.93f,0f,0f);
                    if (i%3!=0)
                    {
                        Vector3 leaf = middle + axis*.74f + across*((i%2==0?-.048f:.048f) + sweep*.057f);
                        mesh.Stem(middle,leaf,Vector3.up,.006f,tint*.95f,0f,0f);
                    }
                    mesh.EarPair(neck,axis,across,Vector3.up,.056f,key&1,0f,
                        .94f+.06f*WheatField.Noise(key,273));
                }
                else
                    mesh.Ear(neck,axis,across*.065f,Color.white*.98f,key&1,0f);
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
                float length = .59f + WheatField.Noise(key, 186) * .39f;
                float stem = .0038f + WheatField.Noise(key, 187) * .0017f;
                Vector3 a = new Vector3(u * .53f, -.059f, v * .53f);
                Vector3 b = new Vector3(u * .53f, length, v * .53f) + lean * (.041f + WheatField.Noise(key, 188) * .129f);
                Vector3 mid = Vector3.Lerp(a, b, .59f) - lean * .015f;
                Color straw = Color.Lerp(FarmWorld.Hex(0xb18a50), FarmWorld.Hex(0xd5b87d), WheatField.Noise(key, 189));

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
                float earLength = .151f + WheatField.Noise(key, 190) * .058f;
                float width = .070f + WheatField.Noise(key, 191) * .023f;
                float amber = .91f + WheatField.Noise(key, 192) * .12f;
                Vector3 axis = Vector3.up * earLength + lean * (.022f + WheatField.Noise(key, 193) * .051f);
                mesh.EarPair(b,axis,across,lean,width*(detail==0?1.12f:1f),atlas,1f,amber);
            }
            return mesh.Build("Wheat cluster " + detail + " / " + variant);
        }

        private sealed class Draft
        {
            private static readonly Vector2[] StrawProfile =
            {
                new Vector2(.86f,0f), new Vector2(.96f,.15f), new Vector2(.98f,.39f),
                new Vector2(.88f,.66f), new Vector2(.68f,.89f), new Vector2(.40f,.97f)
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
                    float edge = .82f + WheatField.Noise(side+seed,227)*.21f;
                    float z = Mathf.Sin(angle)*band.x*edge;
                    float x = Mathf.Cos(angle)*band.x*edge*(.86f+.17f*z);
                    float rise = band.y*(.84f + WheatField.Noise(side+seed,228)*.21f) * (1f+.12f*z);
                    float light = .51f + band.y*.47f + WheatField.Noise(side+level*37+seed,229)*.085f;
                    Vector2 uv = WheatGrainAtlas.UV(WheatGrainAtlas.StrawSlice,.5f+x*.45f,.5f+z*.41f+rise*.05f);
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
                Add(bottom+rotation*new Vector3(size.x*.046f,size.y,size.z*.108f),Color.white*.98f,0f,1f,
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
