using UnityEngine;
using UnityEngine.Rendering;

namespace WheatHarvest
{
    internal static class FarmVegetation
    {
        private static readonly Color Sage = FarmWorld.Hex(0x617747);
        private static readonly Color Grass = FarmWorld.Hex(0x889555);
        private static readonly Color DryGrass = FarmWorld.Hex(0xaaa271);
        private static readonly Color MeadowBlue = FarmWorld.Hex(0x738dd3);

        internal static void Build(Transform parent, Material material)
        {
            Verge(parent, material);
            Entrance(parent, material);
            Hollow(parent, material);
            Grove(parent, material, new Vector2(-407, 254), new Vector2(49, 90), 71, 20);
            Grove(parent, material, new Vector2(-391, 469), new Vector2(124, 81), 197, 22);
            Grove(parent, material, new Vector2(-323, 587), new Vector2(112, 78), 182, 24);
            Grove(parent, material, new Vector2(-80, 582), new Vector2(73, 71), 159, 27);
            Grove(parent, material, new Vector2(47, 675), new Vector2(64, 57), 114, 30);
            Grove(parent, material, new Vector2(387, 517), new Vector2(54, 95), 108, 33);
            Grove(parent, material, new Vector2(475, 211), new Vector2(38, 67), 85, 36);
            Grove(parent, material, new Vector2(557, 11), new Vector2(105, 72), 133, 38);
            Grove(parent, material, new Vector2(-171, -107), new Vector2(45, 28), 52, 40);
            Grove(parent, material, new Vector2(1, -64), new Vector2(43, 26), 37, 45);
            Grove(parent, material, new Vector2(-491, 774), new Vector2(154, 91), 264, 48);
            Grove(parent, material, new Vector2(120, 854), new Vector2(154, 127), 264, 51);
            Grove(parent, material, new Vector2(574, 597), new Vector2(165, 59), 231, 53);
            Grove(parent, material, new Vector2(-736, 331), new Vector2(181, 79), 186, 55);
            Grove(parent, material, new Vector2(777, 895), new Vector2(158, 109), 223, 57);
            Grove(parent, material, new Vector2(-913, 1096), new Vector2(170, 144), 237, 61);
        }

        private static void Entrance(Transform parent, Material material)
        {
            var grass = new MeshDraft();
            for (int i = 0; i < 5650; i++)
            {
                float x = -79f + WheatField.Noise(i, 81) * 149f;
                float z = -41f + WheatField.Noise(i, 82) * 81f;
                Vector2 sample = new Vector2(x, z);
                if (InField(sample, -.57f) || InYard(sample) || FarmLandscape.NearRoad(sample, .19f))
                    continue;
                float cluster = Mathf.PerlinNoise(x * .19f + 17f, z * .167f + 5.2f);
                if (cluster < .38f)
                    continue;
                Vector3 root = FarmLandscape.OnGround(new Vector3(x, 0f, z), .008f);
                Color lean = Color.Lerp(FarmWorld.Hex(0x66774e), FarmWorld.Hex(0x9ca16a), cluster);
                Tuft(grass, root, lean, i + 12200, 5);
                if (i % 7 == 0 && cluster > .56f)
                    Wildflower(grass, root, i + 1900, (i & 3) != 0);
            }
            Attach(parent, "Grass on the first headlands", grass, material);
        }

        private static void Verge(Transform parent, Material material)
        {
            foreach (FarmPlan.Lane lane in FarmPlan.Lanes)
            {
                MeshDraft plants = new MeshDraft();
                for (int i = 0; i < lane.Points.Length - 1; i++)
                {
                    Vector2 b = lane.Points[i], c = lane.Points[i + 1];
                    Vector2 along = c - b;
                    Vector2 side = new Vector2(-along.y, along.x).normalized;
                    int count = Mathf.RoundToInt(Vector2.Distance(b, c) * 2.45f);
                    for (int j = 0; j < count; j++)
                    {
                        int key = i * 1229 + j;
                        float t = (j + WheatField.Noise(key, 102)) / count;
                        Vector2 point = Vector2.Lerp(b, c, t);
                        float distance = lane.Width * .91f + WheatField.Noise(key, 103) * 3.65f;
                        Vector2 sample = point + side * distance * ((j & 1) == 0 ? 1f : -1f);
                        if (InYard(sample) || InField(sample, -.56f) || FarmLandscape.NearRoad(sample))
                            continue;
                        Vector3 root = FarmLandscape.OnGround(new Vector3(sample.x, 0f, sample.y), .009f);
                        Color tint = Color.Lerp(Color.Lerp(Sage, Grass, WheatField.Noise(key, 107)),
                            DryGrass, WheatField.Noise(key, 109) * .63f);
                        Tuft(plants, root, tint, key, 5);
                        if (j % 7 == 0 && distance < lane.Width + 1.7f)
                            Wildflower(plants, root, key, j % 3 != 0);
                    }
                }
                Attach(parent, "Road verge", plants, material);
            }

            MeshDraft meadow = new MeshDraft();
            for (int i = 0; i < 2880; i++)
            {
                Vector2 sample = new Vector2(-208f + WheatField.Noise(i, 90) * 285f, -98f + WheatField.Noise(i, 91) * 140f);
                if (InField(sample, .05f) || InYard(sample) || FarmLandscape.NearRoad(sample, .32f))
                    continue;
                Vector3 root = FarmLandscape.OnGround(new Vector3(sample.x, 0f, sample.y), .015f);
                Color tint = Color.Lerp(Sage, DryGrass, WheatField.Noise(i, 92));
                Tuft(meadow, root, tint, i, 5);
                if (i % 12 == 0)
                    Wildflower(meadow, root, i, i % 24 == 0);
            }
            Attach(parent, "Meadow and field margins", meadow, material);
        }

        private static void Hollow(Transform parent, Material material)
        {
            for (int band = 0; band < 7; band++)
            {
                float start = 85 + band * 89;
                var grasses = new MeshDraft();
                for (int i = 0; i < 480; i++)
                {
                    int key = band * 1919 + i;
                    float z = start + WheatField.Noise(key, 96) * 93f;
                    float x = FarmPlan.HollowX(z) + (WheatField.Noise(key, 97) - .5f) * 34f;
                    Vector2 p = new Vector2(x, z);
                    if (InField(p, -.4f) || FarmLandscape.NearRoad(p, .32f))
                        continue;
                    Vector3 root = FarmLandscape.OnGround(new Vector3(x, 0f, z), .015f);
                    Color green = Color.Lerp(FarmWorld.Hex(0x5e8253), FarmWorld.Hex(0x9cac65), WheatField.Noise(key, 98));
                    Tuft(grasses, root, green, key, 5);
                }
                Attach(parent, "Grasses in the shallow valley", grasses, material);
                if ((band & 1) == 0)
                    Grove(parent, material, new Vector2(FarmPlan.HollowX(start + 56) - 6, start + 56),
                        new Vector2(12f + band, 27f), 39, 101 + band);
            }
        }

        private static bool InField(Vector2 position, float margin)
        {
            foreach (FieldLayout plot in FieldLayout.Plots)
                if (plot.Contains(position, margin))
                    return true;
            return false;
        }

        private static bool InYard(Vector2 point) =>
            (point - FarmPlan.BarnYard).sqrMagnitude < 130f
            || FarmPlan.InBarn(new Vector3(point.x,0,point.y),.75f)
            || (point - new Vector2(FarmPlan.TractorShed.x,FarmPlan.TractorShed.z)).sqrMagnitude < 16f
            || (point - new Vector2(FarmPlan.Mill.x, FarmPlan.Mill.z)).sqrMagnitude < 32f
            || (point - new Vector2(FarmPlan.Bakery.x, FarmPlan.Bakery.z - 1f)).sqrMagnitude < 59f;

        private static void Tuft(MeshDraft draft, Vector3 point, Color tint, int seed, int blades)
        {
            for (int i = 0; i < blades; i++)
            {
                int key = seed * 5 + i;
                float angle = WheatField.Noise(key, 104) * Mathf.PI * 2f;
                Vector3 facing = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Vector3 root = point + facing * (WheatField.Noise(key, 105) * .19f);
                float size = .084f + WheatField.Noise(key, 106) * .29f;
                Vector3 mid = root + Vector3.up * (size * .66f) + facing * (size * .15f);
                Vector3 tip = root + Vector3.up * (size * .93f) + facing * (size * .51f);
                Vector3 width = Vector3.Cross(Vector3.up, facing) * (.0048f + size * .024f);
                Vector3 baseWidth = width * .56f, tipWidth = width * .07f;
                Color shade = tint * (.83f + WheatField.Noise(key, 107) * .31f);
                Color baseColor = shade * .89f, tipColor = shade * 1.08f;
                draft.Quad(root - baseWidth, root + baseWidth, mid + width, mid - width,
                    baseColor, baseColor, shade, shade, 0f, 0f, .35f, .35f);
                draft.Quad(mid - width, mid + width, tip + tipWidth, tip - tipWidth,
                    shade, shade, tipColor, tipColor, .35f, .35f, .58f, .58f);
            }
        }

        private static void Wildflower(MeshDraft draft, Vector3 point, int seed, bool chicory)
        {
            Vector3 a = point + Vector3.up * .016f;
            Vector3 b = point + Vector3.up * (.27f + WheatField.Noise(seed, 114) * .23f)
                + Vector3.right * (WheatField.Noise(seed, 115) - .5f) * .08f;
            draft.Quad(a - Vector3.right * .008f, a + Vector3.right * .008f,
                b + Vector3.right * .003f, b - Vector3.right * .003f, Sage, 0f, 0f, .5f, .5f);
            Color petals = chicory ? MeadowBlue : FarmWorld.Hex(0xede7c1);
            Color heart = chicory ? FarmWorld.Hex(0x6373ae) : FarmWorld.Hex(0xe4b84e);
            float radius = chicory ? .047f : .041f;
            for (int i = 0; i < 7; i++)
            {
                float angle = (i / 7f + WheatField.Noise(seed, 116)) * Mathf.PI * 2;
                Vector3 r = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 side = Vector3.Cross(Vector3.up, r);
                draft.Quad(b, b + (r * .7f + side * .34f) * radius, b + r * radius + Vector3.up * .011f,
                    b + (r * .7f - side * .34f) * radius, petals, .5f, .5f, .5f, .5f);
            }
            draft.Bicone(b + Vector3.up * .006f, Vector3.up * .008f, radius * .27f, heart, .5f);
        }

        private static void Grove(Transform parent, Material material, Vector2 center, Vector2 spread, int count, int seed)
        {
            MeshDraft forest = new MeshDraft();
            bool near = FarmPlan.Playable(new Vector3(center.x, 0, center.y));
            for (int i = 0; i < count; i++)
            {
                int key = seed * 700 + i;
                float angle = WheatField.Noise(key, 141) * Mathf.PI * 2f;
                float distance = Mathf.Sqrt(WheatField.Noise(key, 142));
                float wiggle = .77f + Mathf.Sin(angle * 3f + seed) * .18f;
                Vector2 point = center + Vector2.Scale(spread, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))) * distance * wiggle;
                if (InField(point, 1.6f) || FarmLandscape.NearRoad(point, 2.65f) || InYard(point))
                    continue;
                bool hasCrop = false;
                foreach (FarmPlan.Parcel far in FarmPlan.OuterParcels)
                {
                    if (far.Distance(point, 2.5f) <= .6f)
                        continue;
                    hasCrop = true;
                    break;
                }
                if (hasCrop)
                    continue;
                Vector3 root = FarmLandscape.OnGround(new Vector3(point.x, 0, point.y));
                float height = 4.1f + Mathf.Pow(WheatField.Noise(key, 144), .61f) * (near ? 7.6f : 10.1f);
                Color dark = FarmWorld.Hex(0x435945), mid = FarmWorld.Hex(0x778858);
                Color color = Color.Lerp(dark, mid, WheatField.Noise(key, 145));
                Vector3 stem = root + Vector3.up * (height * .59f);
                float girth = height * .047f;
                Color trunk = FarmWorld.Hex(0x5a5a43);
                foreach (Vector3 axis in new[] { Vector3.right, Vector3.forward })
                    forest.Quad(root + axis * girth - Vector3.up * .32f, root - axis * girth - Vector3.up * .32f,
                        stem - axis * girth * .64f, stem + axis * girth * .64f, trunk);
                for (int j = 0; j < 4; j++)
                {
                    int clump = key * 5 + j;
                    Vector3 crown = root + new Vector3((WheatField.Noise(clump, 146) - .5f) * height * .65f,
                        height * (.39f + WheatField.Noise(clump, 147) * .37f),
                        (WheatField.Noise(clump, 148) - .5f) * height * .65f);
                    Vector3 size = new Vector3(.23f + WheatField.Noise(clump,149) * .16f,
                        .23f + WheatField.Noise(clump,150) * .12f,.25f + WheatField.Noise(clump,154) * .10f) * height;
                    Color leaves = color * (.83f + WheatField.Noise(clump,155) * .31f);
                    Canopy(forest,crown,size,leaves,clump,near ? 10 : 7,near ? 6 : 4);
                    if (near)
                    {
                        Vector3 shoot = crown + new Vector3((WheatField.Noise(clump,156)-.5f)*size.x,
                            size.y*(.46f+WheatField.Noise(clump,158)*.27f),(WheatField.Noise(clump,157)-.5f)*size.z);
                        Canopy(forest,shoot,size*.58f,leaves*1.045f,clump+73,7,4);
                    }
                }
                if (near && WheatField.Noise(key, 153) > .43f)
                {
                    Vector3 hedge = FarmLandscape.OnGround(root + new Vector3(-2.2f, 0f, -3f), 1.37f);
                    Canopy(forest, hedge, new Vector3(2.19f, 1.57f, 1.73f), color * .83f, key + 13, 7, 4);
                }
            }
            Attach(parent, "Woodland pocket", forest, material);
        }

        internal static void Canopy(MeshDraft draft, Vector3 center, Vector3 size, Color tint, int seed, int sides, int belts)
        {
            Vector3 Point(int row, int column)
            {
                if (row == 0)
                    return center - Vector3.up * size.y;
                if (row == belts)
                    return center + Vector3.up * size.y;
                column %= sides;
                float theta = (column / (float)sides + .023f * row) * Mathf.PI * 2f;
                float phi = (row / (float)belts - .5f) * Mathf.PI;
                float wave = .86f + WheatField.Noise(seed * 71 + row * 11 + column, 151) * .24f;
                return center + Vector3.Scale(size * wave, new Vector3(Mathf.Cos(theta) * Mathf.Cos(phi),
                    Mathf.Sin(phi), Mathf.Sin(theta) * Mathf.Cos(phi)));
            }
            Color shadow = tint * new Color(.69f, .77f, .83f);
            Color sunlight = tint * new Color(1.13f, 1.10f, 1.025f);
            Color Shade(Vector3 point)
            {
                Vector3 direction = point - center;
                float up = Mathf.Clamp01(direction.y / size.y * .5f + .5f);
                float side = Mathf.Clamp01(.5f - direction.x / size.x * .25f - direction.z / size.z * .25f);
                return Color.Lerp(shadow, sunlight, up * .76f + side * .24f);
            }

            for (int row = 0; row < belts; row++)
            for (int column = 0; column < sides; column++)
            {
                Vector3 a = Point(row, column), b = Point(row + 1, column);
                Vector3 c = Point(row, column + 1), d = Point(row + 1, column + 1);
                if (row > 0)
                    draft.Triangle(a, b, c, Shade(a), Shade(b), Shade(c));
                if (row < belts - 1)
                    draft.Triangle(c, b, d, Shade(c), Shade(b), Shade(d));
            }
        }

        private static void Attach(Transform parent, string name, MeshDraft draft, Material material)
        {
            GameObject mesh = new GameObject(name);
            mesh.transform.SetParent(parent, false);
            mesh.AddComponent<MeshFilter>().sharedMesh = draft.Create(name);
            MeshRenderer renderer = mesh.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
