using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WheatHarvest
{
    internal enum BuildingFinish { Timber, Plaster, Stone, Shingles, BarnPaint, BarnWood, BarnIron, BarnCloth, BarnBrass,
        BaledStraw, BarnShakes, LetterPaper, ForgedSteel, FoundationStone, FoundationMortar }

    internal sealed partial class FarmWorld
    {
        internal static readonly Color Haze = new Color(.735f, .806f, .851f);
        private static readonly Vector3 SunDirection = new Vector3(-.442f,.746f,-.50f).normalized;
        internal static readonly Vector3 Spawn = FarmPlan.Barn + new Vector3(FarmPlan.BarnLetterX + .19f, 0f, 6.05f);
        private readonly Transform root;
        private readonly Material colored;
        private readonly Material foliage;
        private readonly Material surface;
        private Material terrainFinish;
        private readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        private readonly Dictionary<(Color, BuildingFinish, bool, bool, bool), Material> buildingFinishes =
            new Dictionary<(Color, BuildingFinish, bool, bool, bool), Material>();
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
        internal Mesh[] WheatArmfuls => canopy.Armfuls;

        internal FarmWorld(FarmState state)
        {
            root = new GameObject("Farm landscape").transform;
            colored = new Material(Resources.Load<Shader>("HarvestColor"));
            foliage = new Material(colored);
            foliage.SetFloat("_Foliage",1f);
            surface = Resources.Load<Material>("FarmSurface");
            Craft = new FarmCraft();
            buildingShader = Resources.Load<Shader>("FarmBuilding");
            woodGrain = Resources.Load<Texture>("FarmMaterials/WoodGrain");
            canopy = new WheatCanopy();
            coverage = new CropCoverage(state);
            boulder = BoulderMesh();
            var sky = new Material(Resources.Load<Shader>("FarmSky"));
            sky.SetTexture("_Panorama",Resources.Load<Texture2D>("FarmMaterials/SummerSky"));
            // Align the photographed sun with the directional light.
            sky.SetFloat("_AzimuthOffset",.5958f - Mathf.Atan2(SunDirection.x,SunDirection.z) / (2f*Mathf.PI));
            sky.SetColor("_Horizon",Haze);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.73f, .79f, .85f);
            RenderSettings.ambientEquatorColor = new Color(.64f, .66f, .58f);
            RenderSettings.ambientGroundColor = new Color(.44f, .39f, .32f);
            RenderSettings.ambientIntensity = .92f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Haze;
            RenderSettings.fogDensity = .00118f;
            Light sun = new GameObject("Summer sun").AddComponent<Light>();
            sun.transform.SetParent(root);
            sun.transform.rotation = Quaternion.LookRotation(-SunDirection);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .97f, .91f);
            sun.intensity = 1.03f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .73f;
            RenderSettings.sun = sun;
            Shader.SetGlobalVector("_FarmSunDirection",SunDirection);
            QualitySettings.shadowDistance = 65f;

            Landscape();
            looseWheat = canopy.Bundle();
            droppedWheat = canopy.DroppedWheat();
            looseFinish = new Material(canopy.Finish(0,true));
            looseFinish.SetFloat("_Prop", 1f);
            Barn(state);
            SetLetterAddress(state.playerName);
            transportCrate.Restore(RaiseBarnProp(state.cratePose, .25f));
            Van = new DeliveryVan(this, root);
            Van.Sync(state.delivery,1f);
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
            SyncWheelbarrow(state);
            coverage.SetRipeness(state.Owns(Purchase.Ridge));
            bool mill = state.Owns(Purchase.Mill), bakery = state.Owns(Purchase.Bakery);
            SyncBundlingStation(state);
            SyncRestoration(mill,bakery);
            millDamage.SetActive(!mill);
            sailsCloth.SetActive(mill);
            millDoor.sharedMaterial = Surface(mill ? Hex(0x96714d) : Hex(0x644633));
            bakeryDamage.SetActive(!bakery);
            Paint(bakeryDoor.transform, bakery ? Hex(0xa67247) : Hex(0x5d4938), BuildingFinish.Timber);
            foreach (Transform puff in smoke)
                puff.gameObject.SetActive(bakery);
        }

        internal void Tick(FarmState state, float time, float delta)
        {
            TickBarnGates(state,delta);
            Wheelbarrow?.Tick(delta,state.wheelbarrowWheat);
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
            Wheelbarrow?.DisposeCargo();
            canopy.Dispose();
            coverage.Dispose();
            UnityEngine.Object.Destroy(looseWheat);
            UnityEngine.Object.Destroy(droppedWheat);
            foreach (Mesh load in barnWheatLoads)
                UnityEngine.Object.Destroy(load);
            UnityEngine.Object.Destroy(looseFinish);
        }

        internal int Cut(HarvestStroke stroke, bool loadTrailer = false) =>
            fields[0].Cut(stroke, loadTrailer) + fields[1].Cut(stroke, loadTrailer);

        internal int Gather(Vector3 point)
        {
            int amount = fields[0].Gather(point, false);
            return amount > 0 ? amount : fields[1].Gather(point, false);
        }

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
            if (type == PrimitiveType.Cube || type == PrimitiveType.Cylinder)
                ChamferPrimitive(shape,type);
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

        private void Paint(Transform part, Color color, BuildingFinish finish, bool vertexTint = false,
            bool quietWoodGrain = false, bool perBoardGrain = false)
        {
            var profile = (color, finish, vertexTint, quietWoodGrain, perBoardGrain);
            if (!buildingFinishes.TryGetValue(profile, out Material material))
            {
                material = new Material(buildingShader);
                material.SetColor("_Tint", color);
                material.SetFloat("_Finish", (float)finish);
                material.SetFloat("_VertexTint",vertexTint ? 1f : 0f);
                material.SetFloat("_QuietWoodGrain",quietWoodGrain ? 1f : 0f);
                material.SetFloat("_PerBoardGrain",perBoardGrain ? 1f : 0f);
                if (vertexTint)
                    material.SetFloat("_Cull",(float)CullMode.Off);
                if (woodGrain != null && (finish == BuildingFinish.Timber || finish == BuildingFinish.BarnPaint ||
                    finish == BuildingFinish.BarnWood))
                    material.SetTexture("_WoodGrain", woodGrain);
                buildingFinishes.Add(profile, material);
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

        internal Transform ColoredMesh(Transform parent, string name, MeshDraft draft, int smoothVertices = 0)
        {
            Transform part = Group(parent, name, Vector3.zero);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = draft.Create(name,smoothVertices);
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = colored;
            return part;
        }

        private void Landscape()
        {
            terrainFinish = FarmLandscape.BuildGround(root, coverage);
            FarmVegetation.Build(root, foliage);
            Tree(FarmLandscape.OnGround(new Vector3(-67f, 0, -48.6f)), 1.38f, 18);
            Tree(FarmLandscape.OnGround(new Vector3(-127f, 0, -66f)), 1.19f, 12);
            Tree(FarmLandscape.OnGround(new Vector3(-153f, 0, -54f)), 1.52f, 11);
            Tree(FarmLandscape.OnGround(new Vector3(-165f, 0, -64f)), 1.05f, 23);
            Tree(FarmLandscape.OnGround(new Vector3(-147f, 0, -81f)), 1.11f, 28);
            Tree(FarmLandscape.OnGround(new Vector3(-11f, 0, -38f)), 1.07f, 41);
            Fence(new Vector3(-73f, 0, -44.3f), new Vector3(-52.5f, 0, -43.2f), 8);
            Fence(new Vector3(-81.1f, 0, -39.7f), new Vector3(-73f, 0, -44.3f), 4);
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
            for (int i = 0; i < 16; i++)
            {
                int key = seed * 17 + i;
                float spread = tall ? .91f : 1.71f;
                Vector3 at = new Vector3((WheatField.Noise(key, 51) - .5f) * spread * 2f,
                    height * .84f + WheatField.Noise(key, 52) * 1.53f, (WheatField.Noise(key, 53) - .5f) * spread * 2f);
                if (i % 3 == 0)
                    Beam(tree, "Branch", fork, at - Vector3.up * .32f, .10f, Hex(0x66573e));
                Color tint = Color.Lerp(Hex(0x4f6348), Hex(0x87945d), WheatField.Noise(key, 56));
                FarmVegetation.Canopy(leaves, at, new Vector3(.61f + spread * .39f, tall ? 1.42f : 1.08f, .94f),
                    tint, key, 11, 7);
                Vector3 shoot = new Vector3(WheatField.Noise(key,57)-.5f,.55f,WheatField.Noise(key,58)-.5f);
                FarmVegetation.Canopy(leaves,at + shoot,new Vector3(.58f,.65f,.51f),
                    tint * 1.06f,key+19,8,5);
            }
            ColoredMesh(tree, "Layered foliage", leaves).GetComponent<Renderer>().sharedMaterial = foliage;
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
            Color stone = Hex(0xe4cfab), roof = Hex(0xa56045), timber = Hex(0x76513a);
            GameObject hull = Primitive(PrimitiveType.Cylinder, mill, "Mill wall collider",new Vector3(0,2.50f,0),
                new Vector3(5.15f,2.53f,5.15f),stone,true);
            hull.GetComponent<Renderer>().enabled=false;
            var tower = new MeshDraft();
            tower.TurnedProfile(new[]
            {
                new Vector2(.01f,.025f),new Vector2(.01f,2.526f),new Vector2(.13f,2.574f),
                new Vector2(.32f,2.565f),new Vector2(4.99f,2.275f),new Vector2(5.12f,2.26f),
                new Vector2(5.12f,.025f)
            },Vector3.up,48,stone);
            millTower = ColoredMesh(mill,"Tapered limewashed tower",tower);
            for (int row = 0; row < 8; row++)
            for (int i = 0; i < 16; i++)
            {
                int key = row * 16 + i;
                float angle = i * Mathf.PI / 8 + row * .20f;
                if (WheatField.Noise(key, 67) < .78f)
                    continue;
                float height=.34f+row*.56f;
                float r = 2.56f - .062f*(height-.32f);
                Transform joint = BuildingBox(mill, "Exposed limewashed stone", new Vector3(Mathf.Sin(angle) * r,
                    height, Mathf.Cos(angle) * r),
                    new Vector3(.48f, .24f, .072f), Color.Lerp(stone, Hex(0x9e8c6f), .46f+WheatField.Noise(key, 68) * .30f),
                    BuildingFinish.Stone);
                joint.localEulerAngles = new Vector3(0, angle * Mathf.Rad2Deg, 0);
            }
            MeshDraft tiles = new MeshDraft();
            Vector3 ShinglePoint(float slope,float angle)
            {
                float r = Mathf.Lerp(2.84f,.069f,Mathf.Pow(slope,.84f));
                return new Vector3(Mathf.Cos(angle)*r,5.02f+2.10f*slope,Mathf.Sin(angle)*r);
            }
            for (int ring=0; ring<9; ring++)
            for (int i=0; i<36; i++)
            {
                float a=i*Mathf.PI/18f,b=(i+1)*Mathf.PI/18f;
                tiles.Quad(ShinglePoint(ring/9f,a),ShinglePoint((ring+1)/9f,a),
                    ShinglePoint((ring+1)/9f,b),ShinglePoint(ring/9f,b),roof);
                if (ring<1)
                    tiles.Quad(ShinglePoint(0f,a),ShinglePoint(0f,b),ShinglePoint(0f,b)+Vector3.down*.102f,
                        ShinglePoint(0f,a)+Vector3.down*.102f,timber);
            }
            millRoof = ColoredMesh(mill,"Conical shingle roof",tiles);
            Primitive(PrimitiveType.Sphere,mill,"Terracotta finial",new Vector3(0,7.143f,0),
                new Vector3(.173f,.257f,.173f),roof);
            Renderer door = BuildMillDoor(mill,timber);
            Window(mill,new Vector3(0,3.55f,-2.365f),.54f,.75f);
            Transform damage = Group(mill, "Boards over mill door", new Vector3(0f, 1.0f, -2.70f));
            Beam(damage, "Board", new Vector3(-.76f, -.45f, 0), new Vector3(.77f, .59f, 0), .14f, Hex(0x927052));
            Beam(damage, "Board", new Vector3(-.75f, .56f, -.037f), new Vector3(.72f, -.38f, -.037f), .16f, Hex(0x8e684d));
            Transform sails = Group(mill, "Sail axle", new Vector3(0f, 5.22f, -2.87f));
            sails.localEulerAngles = new Vector3(0,0,44f);
            Primitive(PrimitiveType.Cylinder, sails, "Hub", Vector3.zero, new Vector3(.59f, .22f, .59f), timber)
                .transform.localEulerAngles = new Vector3(90, 0, 0);
            Transform cloth = Group(sails, "New sailcloth", Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                Quaternion rotation = Quaternion.Euler(0, 0, 90f * i);
                Vector3 P(float x, float y, float z = 0) => rotation * new Vector3(x, y, z);
                Beam(sails, "Sail spar", P(0, .14f), P(0, 3.30f), .13f, timber);
                Beam(sails, "Lattice edge", P(.69f, 1.07f), P(.69f, 3.22f), .078f, timber);
                Beam(sails,"Middle lattice batten",P(.35f,1.10f),P(.35f,3.21f),.055f,Hex(0x927756));
                for (int r = 0; r < 8; r++)
                    Beam(sails, "Lattice batten", P(0, 1.13f + r * .29f), P(.71f, 1.13f + r * .29f), .062f, Hex(0x967c5e));
                Transform panel = Box(cloth,"Partly furled linen",P(.55f,2.15f,.052f),
                    new Vector3(.232f,2.02f,.045f),Hex(0xd6c197));
                panel.localRotation = rotation;
            }
            return (damage.gameObject, door, sails, cloth.gameObject);
        }

        private Renderer BuildMillDoor(Transform mill,Color timber)
        {
            const float face=-2.611f, shoulder=1.62f;
            Vector3 Point(float a,float width,float rise,float z) =>
                new Vector3(Mathf.Cos(a)*width,shoulder+Mathf.Sin(a)*rise,z);
            var oak=new MeshDraft();
            var casing=new MeshDraft();
            oak.Quad(new Vector3(-.616f,.105f,face),new Vector3(-.616f,shoulder,face),
                new Vector3(.616f,shoulder,face),new Vector3(.616f,.105f,face),timber);
            Color frame=Hex(0xaf9675);
            for (int i=0; i<15; i++)
            {
                float a=i*Mathf.PI/15f,b=(i+1)*Mathf.PI/15f;
                oak.Triangle(new Vector3(0,shoulder,face),Point(b,.616f,.335f,face),Point(a,.616f,.335f,face),timber);
                casing.Quad(Point(a,.621f,.340f,face-.027f),Point(b,.621f,.340f,face-.027f),
                    Point(b,.783f,.495f,face+.058f),Point(a,.783f,.495f,face+.058f),frame);
            }
            ColoredMesh(mill,"Rounded timber door",oak);
            ColoredMesh(mill,"Arched stone surround",casing);
            foreach (float side in new[] {-1f,1f})
                BuildingBox(mill,"Stone jamb",new Vector3(side*.700f,.858f,-2.503f),
                    new Vector3(.171f,1.520f,.255f),frame,BuildingFinish.Stone);
            for (int i=0; i<5; i++)
                Box(mill,"Door board seam",new Vector3(-.403f+i*.203f,.889f,face-.008f),
                    new Vector3(.010f,1.52f,.012f),Hex(0x745637));
            Box(mill,"Forged mill latch",new Vector3(.338f,1.055f,face-.030f),
                new Vector3(.136f,.058f,.044f),Hex(0x535147));
            return mill.Find("Rounded timber door").GetComponent<Renderer>();
        }

        private (GameObject, Renderer, Transform) Bakery()
        {
            Transform bakery = Group(root, "Bakery", FarmLandscape.OnGround(FarmPlan.Bakery, -.08f));
            Color plaster = Hex(0xe4c898), brick = Hex(0xb57954), timber = Hex(0x74543e);
            bakeryWalls = BuildingBox(bakery, "Plaster walls", new Vector3(0, 1.27f, 0), new Vector3(5.15f, 2.54f, 4.0f),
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
            Transform door = BuildingBox(bakery,"Bakery door",new Vector3(-.78f,.99f,-2.04f),
                new Vector3(1.10f,1.94f,.10f),timber,BuildingFinish.Timber);
            for (int i=0; i<5; i++)
                Box(bakery,"Bakery door board seam",new Vector3(-1.145f+i*.1825f,.99f,-2.093f),
                    new Vector3(.012f,1.882f,.008f),Hex(0x654730));
            foreach (float x in new[] {-1.352f,-.208f})
                BuildingBox(bakery,"Bakery door jamb",new Vector3(x,1.01f,-2.076f),
                    new Vector3(.10f,2.01f,.145f),timber,BuildingFinish.Timber);
            BuildingBox(bakery,"Bakery door head",new Vector3(-.78f,2.026f,-2.078f),
                new Vector3(1.26f,.13f,.147f),timber,BuildingFinish.Timber);
            Box(bakery,"Bakery door latch",new Vector3(-.368f,1.01f,-2.116f),
                new Vector3(.131f,.045f,.058f),Hex(0x615448));
            Window(bakery, new Vector3(1.09f, 1.44f, -2.075f), 1.17f, .95f);
            SideWindow(bakery, new Vector3(2.62f, 1.46f, .14f), 90f, .76f, .80f);
            SideWindow(bakery, new Vector3(-2.62f, 1.47f, -.39f), -90f, .76f, .80f);
            SideWindow(bakery, new Vector3(.61f, 1.43f, 2.08f), 0f, .91f, .82f);
            Transform damage = Group(bakery, "Boarded bakery", new Vector3(-.78f, 1.13f, -2.13f));
            Beam(damage, "Board", new Vector3(-.62f, -.39f, 0f), new Vector3(.63f, .47f, 0f), .14f, Hex(0x967253));
            Beam(damage, "Board", new Vector3(-.62f, .46f, -.04f), new Vector3(.63f, -.38f, -.04f), .14f, Hex(0x89694e));
            Crate(bakery, new Vector3(1.87f, 0, -2.1f), .44f);
            bakeryCanopy = BuildBakeryCanopy(bakery);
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
