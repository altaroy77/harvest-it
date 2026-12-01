using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WheatHarvest
{
    internal enum BuildingFinish { Timber, Plaster, Stone, Shingles }

    internal sealed partial class FarmWorld
    {
        internal static readonly Color Haze = new Color(.73f, .84f, .90f);
        internal static readonly Vector3 Spawn = FarmPlan.Barn + new Vector3(-2.10f, 0f, 6.05f);
        private readonly Transform root;
        private readonly Material colored;
        private readonly Material surface;
        private readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        private readonly Dictionary<(Color, BuildingFinish), Material> buildingFinishes =
            new Dictionary<(Color, BuildingFinish), Material>();
        private readonly Shader buildingShader;
        private readonly Texture woodGrain;
        private readonly Mesh boulder;
        private readonly GameObject millDamage, bakeryDamage;
        private readonly Renderer millDoor, bakeryDoor;
        private readonly Transform millSails;
        private readonly GameObject sailsCloth;
        private readonly Transform chimney;
        private readonly Transform[] smoke;
        private readonly WheatField[] fields;
        private readonly WheatCanopy canopy;
        private readonly CropCoverage coverage;
        private readonly Plane[] cropFrustum = new Plane[6];
        private readonly CommandBuffer cropCommands = new CommandBuffer { name = "Standing and cut wheat" };
        private Camera cropCamera;
        private Vector3 cropTrail;
        private static readonly int BodyUniform = Shader.PropertyToID("_FieldBody");
        private static readonly int TrailUniform = Shader.PropertyToID("_FieldTrail");
        internal readonly FarmCraft Craft;
        internal readonly DeliveryVan Van;

        internal FarmWorld(FarmState state)
        {
            root = new GameObject("Farm landscape").transform;
            colored = new Material(Resources.Load<Shader>("HarvestColor"));
            surface = Resources.Load<Material>("FarmSurface");
            Craft = new FarmCraft();
            buildingShader = Resources.Load<Shader>("FarmBuilding");
            woodGrain = Resources.Load<Texture>("FarmMaterials/WoodGrain");
            canopy = new WheatCanopy();
            coverage = new CropCoverage(state);
            boulder = BoulderMesh();
            RenderSettings.skybox = new Material(Resources.Load<Shader>("FarmSky"));
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.77f, .85f, .94f);
            RenderSettings.ambientEquatorColor = new Color(.67f, .70f, .59f);
            RenderSettings.ambientGroundColor = new Color(.47f, .40f, .30f);
            RenderSettings.ambientIntensity = .96f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Haze;
            RenderSettings.fogDensity = .00096f;
            Light sun = new GameObject("Summer sun").AddComponent<Light>();
            sun.transform.SetParent(root);
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(.46f, -.72f, .52f));
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .958f, .853f);
            sun.intensity = 1.06f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .62f;
            QualitySettings.shadowDistance = 65f;

            Landscape();
            looseWheat = canopy.Bundle();
            looseFinish = new Material(canopy.Finish(0,true));
            looseFinish.SetFloat("_Prop", 1f);
            Barn();
            transportCrate.Restore(state.cratePose);
            Van = new DeliveryVan(this, root);
            BuildWorkshop(state);
            (millDamage, millDoor, millSails, sailsCloth) = Mill();
            (bakeryDamage, bakeryDoor, chimney) = Bakery();
            Cottages();
            BuildWorkstations(state);
            smoke = new Transform[7];
            for (int i = 0; i < smoke.Length; i++)
                smoke[i] = Rock(root, "Chimney smoke", chimney.position, Vector3.one * .25f,
                    new Color(.71f, .68f, .59f), i);
            fields = new[]
            {
                new WheatField(root, colored, coverage, state, 0),
                new WheatField(root, colored, coverage, state, 1)
            };
            Renew(state);
        }

        internal void Renew(FarmState state)
        {
            coverage.SetRipeness(state.Owns(Purchase.Ridge));
            bool mill = state.Owns(Purchase.Mill), bakery = state.Owns(Purchase.Bakery);
            millDamage.SetActive(!mill);
            sailsCloth.SetActive(mill);
            millDoor.sharedMaterial = Surface(mill ? Hex(0x526653) : Hex(0x3e3029));
            bakeryDamage.SetActive(!bakery);
            bakeryDoor.sharedMaterial = Surface(bakery ? Hex(0xaa613b) : Hex(0x473b30));
            foreach (Transform puff in smoke)
                puff.gameObject.SetActive(bakery);
        }

        internal void Tick(FarmState state, float time, float delta)
        {
            for (int i = 0; i < fields.Length; i++)
                if (state.Grow(i, delta))
                    fields[i].FinishSowing();
            if (state.Owns(Purchase.Mill))
                millSails.Rotate(0f, 0f, delta * 20f, Space.Self);
            if (!state.Owns(Purchase.Bakery))
                return;
            for (int i = 0; i < smoke.Length; i++)
            {
                float phase = Mathf.Repeat(time * .27f + i / (float)smoke.Length, 1f);
                smoke[i].position = chimney.position + new Vector3(phase * 2.2f, phase * 3.0f, phase * .67f);
                smoke[i].localScale = Vector3.one * (.11f + Mathf.Sin(phase * Mathf.PI) * .46f);
            }
        }

        internal void PrepareCrops(Camera camera)
        {
            Vector3 eyePosition = camera.transform.position;
            Vector3 feet = eyePosition - Vector3.up * 1.59f;
            if ((cropTrail - feet).sqrMagnitude > 6f)
                cropTrail = feet;
            cropTrail = Vector3.Lerp(cropTrail, feet, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 8f));
            coverage.Upload();
            if (cropCamera != camera)
            {
                if (cropCamera != null)
                    cropCamera.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha, cropCommands);
                cropCamera = camera;
                camera.AddCommandBuffer(CameraEvent.BeforeForwardAlpha, cropCommands);
            }
            cropCommands.Clear();
            cropCommands.SetGlobalVector(BodyUniform, new Vector4(feet.x, feet.y, feet.z, 1f));
            cropCommands.SetGlobalVector(TrailUniform, new Vector4(cropTrail.x, cropTrail.y, cropTrail.z,
                Mathf.Clamp01((cropTrail - feet).magnitude * 2.2f)));
            GeometryUtility.CalculateFrustumPlanes(camera, cropFrustum);
            Vector3 eye = camera.transform.position;
            foreach (WheatField field in fields)
                field.Draw(cropCommands, canopy, eye, cropFrustum);
        }

        internal void DisposeCrops()
        {
            if (cropCamera != null)
                cropCamera.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha, cropCommands);
            cropCommands.Dispose();
            canopy.Dispose();
            coverage.Dispose();
            UnityEngine.Object.Destroy(looseWheat);
            UnityEngine.Object.Destroy(looseFinish);
        }

        internal int Cut(HarvestStroke stroke, bool loadTrailer = false) =>
            fields[0].Cut(stroke, loadTrailer) + fields[1].Cut(stroke, loadTrailer);

        internal int Gather(Vector3 point) => fields[0].Gather(point, false) + fields[1].Gather(point, false);

        internal bool CanGather(Vector3 point) => fields[0].Gather(point, true) > 0 || fields[1].Gather(point, true) > 0;
        internal bool HasStandingWheat(Vector3 point) => fields[0].HasStandingNear(point) || fields[1].HasStandingNear(point);

        internal static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f,
            ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        internal Material Surface(Color color)
        {
            if (materials.TryGetValue(color, out Material found))
                return found;
            Material material = new Material(surface)
            {
                color = color
            };
            material.SetFloat("_Glossiness", .09f);
            materials.Add(color, material);
            return material;
        }

        internal GameObject Primitive(PrimitiveType type, Transform parent, string name, Vector3 position,
            Vector3 scale, Color color, bool solid = false)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = Surface(color);
            if (!solid && shape.TryGetComponent(out Collider collider))
                collider.enabled = false;
            return shape;
        }

        internal Transform Box(Transform parent, string name, Vector3 point, Vector3 size, Color color, bool solid = false) =>
            Primitive(PrimitiveType.Cube, parent, name, point, size, color, solid).transform;

        internal Transform BuildingBox(Transform parent, string name, Vector3 point, Vector3 size, Color color,
            BuildingFinish finish, bool solid = false)
        {
            Transform part = Box(parent, name, point, size, color, solid);
            Paint(part, color, finish);
            return part;
        }

        private void Paint(Transform part, Color color, BuildingFinish finish)
        {
            if (!buildingFinishes.TryGetValue((color, finish), out Material material))
            {
                material = new Material(buildingShader);
                material.SetColor("_Tint", color);
                material.SetFloat("_Finish", (float)finish);
                if (finish == BuildingFinish.Timber && woodGrain != null)
                    material.SetTexture("_WoodGrain", woodGrain);
                buildingFinishes.Add((color, finish), material);
            }
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        private Transform Group(Transform parent, string name, Vector3 point)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = point;
            return group;
        }

        internal void ColoredMesh(Transform parent, string name, MeshDraft draft)
        {
            Transform part = Group(parent, name, Vector3.zero);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = draft.Create(name);
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = colored;
        }

        private void Landscape()
        {
            FarmLandscape.BuildGround(root, coverage);
            FarmVegetation.Build(root, colored);
            Tree(FarmLandscape.OnGround(new Vector3(-66f, 0, -43f)), 1.38f, 18);
            Tree(FarmLandscape.OnGround(new Vector3(-127f, 0, -66f)), 1.19f, 12);
            Tree(FarmLandscape.OnGround(new Vector3(-153f, 0, -54f)), 1.52f, 11);
            Tree(FarmLandscape.OnGround(new Vector3(-165f, 0, -64f)), 1.05f, 23);
            Tree(FarmLandscape.OnGround(new Vector3(-147f, 0, -81f)), 1.11f, 28);
            Tree(FarmLandscape.OnGround(new Vector3(-11f, 0, -38f)), 1.07f, 41);
            Fence(new Vector3(-64f, 0, -40.5f), new Vector3(-51f, 0, -40.25f), 6);
            Fence(new Vector3(-69f, 0, -33f), new Vector3(-64f, 0, -40.5f), 4);
            Fence(new Vector3(-159f, 0, -72f), new Vector3(-169f, 0, -77f), 4);
            Fence(new Vector3(-295f, 0, 168f), new Vector3(-304f, 0, 173f), 4);
        }

        private Mesh BoulderMesh()
        {
            MeshDraft mesh = new MeshDraft();
            Vector3 Point(int latitude, int segment)
            {
                float angle = (segment % 7) * (Mathf.PI * 2 / 7f) + latitude * .27f;
                float pitch = latitude * (Mathf.PI / 4) - Mathf.PI * .5f;
                float radius = .87f + WheatField.Noise(latitude * 7 + segment % 7, 5) * .21f;
                return new Vector3(Mathf.Cos(angle) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Sin(angle) * Mathf.Cos(pitch)) * radius;
            }
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 7; x++)
            {
                if (y > 0)
                    mesh.Triangle(Point(y, x), Point(y + 1, x), Point(y, x + 1), Color.white);
                if (y < 3)
                    mesh.Triangle(Point(y, x + 1), Point(y + 1, x), Point(y + 1, x + 1), Color.white);
            }
            return mesh.Create("Faceted rock and foliage");
        }

        private Transform Rock(Transform parent, string name, Vector3 point, Vector3 scale, Color tint, int seed)
        {
            Transform rock = Group(parent, name, point);
            rock.localScale = scale;
            rock.localRotation = Quaternion.Euler(0f, WheatField.Noise(seed, 61) * 360f, 0f);
            rock.gameObject.AddComponent<MeshFilter>().sharedMesh = boulder;
            rock.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Surface(tint);
            return rock;
        }

        private void Tree(Vector3 point, float scale, int seed, bool tall = false)
        {
            Transform tree = Group(root, "Tree", point);
            tree.localScale = Vector3.one * scale;
            float height = tall ? 5.0f : 3.25f;
            Vector3 fork = new Vector3(.12f, height * .57f, -.10f);
            Beam(tree, "Trunk", Vector3.down * .07f, fork, .23f, Hex(0x655843));
            MeshDraft leaves = new MeshDraft();
            for (int i = 0; i < 12; i++)
            {
                int key = seed * 17 + i;
                float spread = tall ? .91f : 1.71f;
                Vector3 at = new Vector3((WheatField.Noise(key, 51) - .5f) * spread * 2f,
                    height * .84f + WheatField.Noise(key, 52) * 1.53f, (WheatField.Noise(key, 53) - .5f) * spread * 2f);
                if (i % 3 == 0)
                    Beam(tree, "Branch", fork, at - Vector3.up * .32f, .10f, Hex(0x66573e));
                Color tint = Color.Lerp(Hex(0x52724f), Hex(0x94aa65), WheatField.Noise(key, 56));
                FarmVegetation.Canopy(leaves, at, new Vector3(.61f + spread * .39f, tall ? 1.42f : 1.08f, .94f),
                    tint, key, 10, 6);
            }
            ColoredMesh(tree, "Layered foliage", leaves);
        }

        private void Fence(Vector3 start, Vector3 end, int sections)
        {
            Color wood = Hex(0x987754);
            for (int i = 0; i <= sections; i++)
            {
                Vector3 point = FarmLandscape.OnGround(Vector3.Lerp(start, end, i / (float)sections));
                Box(root, "Fence post", point + Vector3.up * .51f, new Vector3(.13f, 1.02f, .13f),
                    i % 3 == 0 ? Hex(0x7d6146) : wood);
                if (i == sections)
                    break;
                Vector3 next = FarmLandscape.OnGround(Vector3.Lerp(start, end, (i + 1) / (float)sections));
                Beam(root, "Fence rail", point + Vector3.up * .7f, next + Vector3.up * .69f, .075f, wood);
                Beam(root, "Fence rail", point + Vector3.up * .38f, next + Vector3.up * .40f, .073f, wood);
            }
        }

        private void Beam(Transform parent, string name, Vector3 a, Vector3 b, float thickness, Color tint)
        {
            Transform beam = Box(parent, name, (a + b) / 2f, new Vector3(thickness, (b - a).magnitude, thickness), tint);
            beam.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
        }

        private (GameObject, Renderer, Transform, GameObject) Mill()
        {
            Transform mill = Group(root, "Old mill", FarmLandscape.OnGround(FarmPlan.Mill, -.10f));
            Color stone = Hex(0xdac59d), roof = Hex(0x8b5645), timber = Hex(0x704e36);
            GameObject tower = Primitive(PrimitiveType.Cylinder, mill, "Stone tower", new Vector3(0, 2.56f, 0),
                new Vector3(5.15f, 2.62f, 5.15f), stone, true);
            Paint(tower.transform, stone, BuildingFinish.Stone);
            for (int row = 0; row < 8; row++)
            for (int i = 0; i < 16; i++)
            {
                int key = row * 16 + i;
                float angle = i * Mathf.PI / 8 + row * .20f;
                if (WheatField.Noise(key, 67) < .78f)
                    continue;
                float r = 2.532f;
                Transform joint = BuildingBox(mill, "Exposed limewashed stone", new Vector3(Mathf.Sin(angle) * r,
                    .34f + row * .56f, Mathf.Cos(angle) * r),
                    new Vector3(.54f, .27f, .095f), Color.Lerp(stone, Hex(0x9e8c6f), WheatField.Noise(key, 68) * .54f),
                    BuildingFinish.Stone);
                joint.localEulerAngles = new Vector3(0, angle * Mathf.Rad2Deg, 0);
            }
            MeshDraft tiles = new MeshDraft();
            for (int i = 0; i < 14; i++)
            {
                Vector3 Eave(int index)
                {
                    float angle = index * Mathf.PI / 7;
                    return new Vector3(Mathf.Cos(angle) * 2.87f, 5.02f, Mathf.Sin(angle) * 2.87f);
                }
                tiles.Triangle(Eave(i + 1), Eave(i), new Vector3(0, 7.1f, 0),
                    Color.Lerp(roof, timber, WheatField.Noise(i, 76) * .35f));
            }
            ColoredMesh(mill, "Conical shingle roof", tiles);
            Paint(mill.Find("Conical shingle roof"), roof, BuildingFinish.Shingles);
            Transform door = Box(mill, "Mill door", new Vector3(0, 1f, -2.55f), new Vector3(1.40f, 2.0f, .19f), timber);
            Window(mill, new Vector3(.87f, 3.52f, -2.45f), .54f, .79f);
            Transform damage = Group(mill, "Boards over mill door", new Vector3(0f, 1.0f, -2.70f));
            Beam(damage, "Board", new Vector3(-.76f, -.45f, 0), new Vector3(.77f, .59f, 0), .14f, Hex(0x927052));
            Beam(damage, "Board", new Vector3(-.75f, .56f, -.037f), new Vector3(.72f, -.38f, -.037f), .16f, Hex(0x8e684d));
            Transform sails = Group(mill, "Sail axle", new Vector3(0f, 5.22f, -2.87f));
            sails.localEulerAngles = new Vector3(0, 0, 18);
            Primitive(PrimitiveType.Cylinder, sails, "Hub", Vector3.zero, new Vector3(.59f, .22f, .59f), timber)
                .transform.localEulerAngles = new Vector3(90, 0, 0);
            Transform cloth = Group(sails, "New sailcloth", Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                Quaternion rotation = Quaternion.Euler(0, 0, 90f * i);
                Vector3 P(float x, float y, float z = 0) => rotation * new Vector3(x, y, z);
                Beam(sails, "Sail spar", P(0, .14f), P(0, 3.30f), .13f, timber);
                Beam(sails, "Lattice edge", P(.69f, 1.07f), P(.69f, 3.22f), .078f, timber);
                for (int r = 0; r < 8; r++)
                    Beam(sails, "Lattice batten", P(0, 1.13f + r * .29f), P(.71f, 1.13f + r * .29f), .062f, Hex(0x967c5e));
                Transform panel = Box(cloth, "Linen panel", P(.35f, 2.16f, -.052f),
                    new Vector3(.62f, 2.02f, .021f), Hex(0xe4d1a5));
                panel.localRotation = rotation;
            }
            return (damage.gameObject, door.GetComponent<Renderer>(), sails, cloth.gameObject);
        }

        private (GameObject, Renderer, Transform) Bakery()
        {
            Transform bakery = Group(root, "Bakery", FarmLandscape.OnGround(FarmPlan.Bakery, -.08f));
            Color plaster = Hex(0xe4c898), brick = Hex(0xb57954), timber = Hex(0x74543e);
            BuildingBox(bakery, "Plaster walls", new Vector3(0, 1.27f, 0), new Vector3(5.15f, 2.54f, 4.0f),
                plaster, BuildingFinish.Plaster, true);
            BuildingBox(bakery, "Rubble foundation", new Vector3(0, .18f, 0), new Vector3(5.28f, .52f, 4.11f),
                Hex(0xa3957a), BuildingFinish.Stone);
            Roof(bakery, 5.65f, 4.47f, 2.55f, 1.49f, brick, Hex(0x815341));
            BuildingBox(bakery, "Brick chimney", new Vector3(1.43f, 3.49f, .47f), new Vector3(.82f, 2.00f, .71f),
                brick, BuildingFinish.Stone);
            for (int i = 0; i < 5; i++)
                Box(bakery, "Mortar joint", new Vector3(1.43f, 3.31f + i * .24f, .47f),
                    new Vector3(.827f, .022f, .717f), Hex(0xba8567));
            Box(bakery, "Chimney cap", new Vector3(1.43f, 4.5f, .47f), new Vector3(.97f, .19f, .85f), Hex(0x6b5144));
            Transform chimney = Group(bakery, "Chimney outlet", new Vector3(1.43f, 4.62f, .47f));
            Transform door = Box(bakery, "Bakery door", new Vector3(-.78f, .99f, -2.04f), new Vector3(1.10f, 1.94f, .10f), timber);
            Window(bakery, new Vector3(1.09f, 1.44f, -2.075f), 1.17f, .95f);
            SideWindow(bakery, new Vector3(2.62f, 1.46f, .14f), 90f, .76f, .80f);
            SideWindow(bakery, new Vector3(-2.62f, 1.47f, -.39f), -90f, .76f, .80f);
            SideWindow(bakery, new Vector3(.61f, 1.43f, 2.08f), 0f, .91f, .82f);
            Transform damage = Group(bakery, "Boarded bakery", new Vector3(-.78f, 1.13f, -2.13f));
            Beam(damage, "Board", new Vector3(-.62f, -.39f, 0f), new Vector3(.63f, .47f, 0f), .14f, Hex(0x967253));
            Beam(damage, "Board", new Vector3(-.62f, .46f, -.04f), new Vector3(.63f, -.38f, -.04f), .14f, Hex(0x89694e));
            Crate(bakery, new Vector3(1.87f, 0, -2.1f), .44f);
            return (damage.gameObject, door.GetComponent<Renderer>(), chimney);
        }

        private void Cottages()
        {
            Vector2[] positions = FarmPlan.Outline(-167,-69, -154,-87, -178,-91, -120,-65);
            for (int i = 0; i < positions.Length; i++)
            {
                Vector2 p = positions[i];
                Transform cottage = Group(root, "Village outbuilding", FarmLandscape.OnGround(new Vector3(p.x, 0f, p.y), -.17f));
                cottage.localEulerAngles = new Vector3(0f, 13f + i * 8f, 0f);
                float width = 4.4f + i * .72f, depth = 3.5f + i * .34f;
                Color wood = Color.Lerp(Hex(0x9b8161), Hex(0x6f7160), i * .24f);
                BuildingBox(cottage, "Board siding", new Vector3(0, 1.13f, 0), new Vector3(width, 2.26f, depth),
                    wood, BuildingFinish.Timber, true);
                Roof(cottage, width + .43f, depth + .31f, 2.24f, 1.33f, Hex(i % 2 == 0 ? 0x74624c : 0x986a51), Hex(0x654e3a));
                Box(cottage, "Dark entry", new Vector3(-.62f, .94f, depth * .51f), new Vector3(.84f, 1.76f, .11f), Hex(0x5f5140));
                Window(cottage, new Vector3(.99f, 1.38f, depth * .515f), .67f, .68f);
            }
        }

        private void Window(Transform parent, Vector3 center, float width, float height)
        {
            Box(parent, "Window frame", center, new Vector3(width + .14f, height + .13f, .08f), Hex(0x705238));
            Box(parent, "Glass", center, new Vector3(width, height, .10f), Hex(0x465854));
            Box(parent, "Sill", center + Vector3.down * height * .51f, new Vector3(width + .21f, .08f, .22f), Hex(0xc0a276));
            Box(parent, "Mullion", center, new Vector3(.05f, height, .127f), Hex(0xae8b61));
            Box(parent, "Transom", center, new Vector3(width, .063f, .129f), Hex(0xae8b61));
        }

        private void SideWindow(Transform parent, Vector3 position, float angle, float width, float height)
        {
            Transform casing = Group(parent, "Timber window casing", position);
            casing.localEulerAngles = new Vector3(0f, angle, 0f);
            Window(casing, Vector3.zero, width, height);
            Color repair = Hex(0xb59669);
            Box(casing, "Top casing", Vector3.up * (height * .5f + .092f), new Vector3(width + .29f, .12f, .17f), repair);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (width * .5f + .09f);
                Box(casing, "Casing nailer", new Vector3(x, 0, 0), new Vector3(.074f, height * 1.04f, .12f), repair);
            }
        }

        private void Roof(Transform parent, float width, float depth, float eaves, float rise, Color tint, Color edge)
        {
            MeshDraft gables = new MeshDraft();
            foreach (int side in new[] { -1, 1 })
            {
                float z = side * depth * .46f;
                gables.Triangle(new Vector3(-width * .465f, eaves, z), new Vector3(0, eaves + rise, z),
                    new Vector3(width * .465f, eaves, z), edge);
                for (int i = 0; i < 7; i++)
                {
                    float slope = i / 7f;
                    float x = side * width * .26f + side * width * .49f * (slope - .43f);
                    Transform tile = BuildingBox(parent, "Roof course", new Vector3(x,
                        eaves + rise * (1f - Mathf.Abs(x) / (width * .51f)), 0f),
                        new Vector3(width * .11f, .105f, depth + .48f),
                        Color.Lerp(tint, edge, WheatField.Noise(i + side * 11, 72) * .27f), BuildingFinish.Shingles);
                    tile.localEulerAngles = new Vector3(0, 0, -side * Mathf.Atan2(rise, width * .51f) * Mathf.Rad2Deg);
                }
            }
            ColoredMesh(parent, "Gables", gables);
            Box(parent, "Ridge cap", new Vector3(0, eaves + rise + .035f, 0), new Vector3(.25f, .16f, depth + .59f), edge);
        }

        private void Crate(Transform parent, Vector3 point, float size)
        {
            Transform crate = Group(parent, "Produce crate", point + Vector3.up * size / 2f);
            crate.localEulerAngles = new Vector3(0, -9f, 0);
            Box(crate, "Crate body", Vector3.zero, Vector3.one * size, Hex(0x9b7a56));
            for (int i = 0; i < 3; i++)
                Box(crate, "Crate seam", Vector3.up * size * (i * .24f - .24f),
                    new Vector3(size * 1.02f, .027f, size * 1.02f), Hex(0x72563d));
        }
    }
}
