using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmCraft
    {
        private readonly Material horizontalWood, verticalWood, steel;

        internal FarmCraft()
        {
            Shader shader = Resources.Load<Shader>("FarmCraft");
            horizontalWood = new Material(shader);
            verticalWood = new Material(shader);
            verticalWood.SetFloat("_GrainAxis", 1f);
            steel = new Material(shader);
            steel.SetFloat("_Steel", 1f);
        }

        internal void Sign(Transform parent, Vector3 position, string name, float height, float turn)
        {
            Transform sign = Part(parent, name, position);
            sign.localRotation = Quaternion.Euler(0, turn, 0);
            float width = name.Length * .057f + .31f;
            Color oldOak = FarmWorld.Hex(0x786046), lighterOak = FarmWorld.Hex(0x907656);
            Color oldFace = FarmWorld.Hex(0x85694c);
            Transform stake = Part(sign, "Split oak stake", new Vector3(.012f, height * .47f - .031f, .022f));
            stake.localEulerAngles = new Vector3(1.7f, 4f, -2.4f);
            Plank(stake, "Saw marks on the post", new Vector3(.096f, height * 1.09f, .086f), oldOak, verticalWood, 29);
            Transform board = Part(sign, "Weathered name board", new Vector3(0, height, -.033f));
            board.localEulerAngles = new Vector3(-1.6f, 0, -.68f);
            Plank(board, "Lettered oak", new Vector3(width, .196f, .036f), oldFace, horizontalWood, name.Length * 4);
            Transform strip = Part(board, "Joined lower slat", new Vector3(.011f, -.133f, .004f));
            strip.localEulerAngles = new Vector3(0f, 0f, 1.2f);
            Plank(strip, "Grey end grain", new Vector3(width * .985f, .063f, .026f), lighterOak, horizontalWood, name.Length * 6);

            MeshDraft hardware = new MeshDraft();
            Color nail = FarmWorld.Hex(0x53463b);
            for (int i = -1; i <= 1; i += 2)
            {
                hardware.Bicone(new Vector3(i * (width * .5f - .076f), .057f, -.026f),
                    -Vector3.forward * .0035f, .009f, nail);
                hardware.Bicone(new Vector3(i * (width * .5f - .073f), -.05f, -.026f),
                    -Vector3.forward * .004f, .008f, nail * .9f);
            }
            Attach(board, "Hammered nails", hardware, steel);

            Transform letters = Part(board, "Painted lettering", new Vector3(0, .002f, -.0205f));
            TextMesh label = letters.gameObject.AddComponent<TextMesh>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
            label.color = FarmWorld.Hex(0xe4d8b8);
            label.text = name;
            label.characterSize = .0159f;
            label.fontSize = 62;
            label.anchor = TextAnchor.MiddleCenter;
        }

        private static void Plank(Transform parent, string name, Vector3 size, Color face, Material wood, int seed)
        {
            MeshDraft plank = new MeshDraft();
            float halfX = size.x * .5f, halfY = size.y * .5f, halfZ = size.z * .5f;
            float bevel = Mathf.Min(.012f, halfZ * .35f);
            Vector2[] outline =
            {
                new Vector2(-halfX + bevel * 1.7f, -halfY), new Vector2(halfX * .05f, -halfY * .986f),
                new Vector2(halfX - bevel, -halfY * .96f), new Vector2(halfX, -halfY * .59f),
                new Vector2(halfX * .994f, halfY * .52f), new Vector2(halfX - bevel * 1.44f, halfY),
                new Vector2(-halfX * .12f, halfY * .973f), new Vector2(-halfX + bevel * 1.27f, halfY),
                new Vector2(-halfX, halfY * .57f), new Vector2(-halfX * .99f, -halfY * .69f)
            };
            const int rings = 4;
            Vector3 Point(int index, int ring)
            {
                Vector2 v = outline[index];
                bool rim = ring == 1 || ring == 2;
                if (!rim)
                {
                    v.x *= 1f - bevel / halfX;
                    v.y *= 1f - bevel / halfY;
                }
                float nick = (WheatField.Noise(index, seed) - .5f) * bevel * .36f;
                float d = ring < 2 ? -halfZ : halfZ;
                if (rim)
                    d += ring == 1 ? bevel : -bevel;
                return new Vector3(v.x + nick, v.y - nick * .51f, d);
            }
            for (int index = 0; index < outline.Length; index++)
            {
                int next = (index + 1) % outline.Length;
                plank.Triangle(-Vector3.forward * halfZ, Point(next, 0), Point(index, 0), face);
                plank.Triangle(Vector3.forward * halfZ, Point(index, rings - 1), Point(next, rings - 1), face * .92f);
                for (int ring = 0; ring < rings - 1; ring++)
                {
                    float tone = ring == 1 ? .79f : .91f;
                    plank.Quad(Point(index, ring), Point(next, ring), Point(next, ring + 1), Point(index, ring + 1), face * tone);
                }
            }
            Attach(parent, name, plank, wood);
        }

        internal void Scythe(Transform parent)
        {
            Color ash = FarmWorld.Hex(0xa8794d), iron = FarmWorld.Hex(0x605e58);
            Vector3 heel = new Vector3(-.045f,.243f,.048f);
            Vector3 gripEnd = new Vector3(.232f,-1.35f,.239f);
            Vector3 Snath(float t)
            {
                float u=1f-t;
                return u*u*u*gripEnd
                    + 3f*u*u*t*new Vector3(.180f,-.835f,.015f)
                    + 3f*u*t*t*new Vector3(-.061f,-.111f,.067f)
                    + t*t*t*heel;
            }
            var wood = new MeshDraft();
            wood.Tube(Snath,t => Vector2.one*Mathf.Lerp(.021f,.019f,t),Vector3.forward,34,12,ash);
            Vector3 grip = Snath(.49f);
            wood.Tube(t => grip+new Vector3(-.192f*t,.025f*t,.034f*t),
                t => Vector2.one*Mathf.Lerp(.017f,.020f,t),Vector3.up,9,10,ash*.95f);
            Attach(parent,"Curved ash snath and side grip",wood,verticalWood);

            var fitting = new MeshDraft();
            fitting.Tube(t => Snath(Mathf.Lerp(.914f,.994f,t)),t => new Vector2(.024f,.027f),
                Vector3.forward,8,12,iron);
            for (int i=0; i<2; i++)
                fitting.Bicone(Snath(.933f+i*.045f)-Vector3.forward*.025f,-Vector3.forward*.006f,.0095f,
                    FarmWorld.Hex(0xa4a199));
            Attach(parent,"Two-rivet iron heel clamp",fitting,steel);

            Color forged = FarmWorld.Hex(0x8c9393), bevel = FarmWorld.Hex(0xc8ccca), back = FarmWorld.Hex(0x646e6d);
            var blade = new MeshDraft();
            float[] across = { -1f,-.67f,.73f,1f,.72f,-.65f };
            float[] thickness = { 0f,-.010f,-.014f,0f,.010f,.008f };
            Color[] faces = { bevel, forged, back, back*.97f, forged*.91f, bevel*.91f };
            Quaternion bladeLay = Quaternion.Euler(-22f,0f,0f);
            Vector3 bladeRoot = new Vector3(-.039f,.245f,.047f);
            Vector3 Edge(float t,int side)
            {
                float width = Mathf.Pow(1f-t,.73f)*(.043f+.014f*Mathf.Sin(t*Mathf.PI));
                float bend = .100f*Mathf.Sin(t*Mathf.PI)-.169f*Mathf.Pow(t,1.3f);
                return bladeRoot + bladeLay * new Vector3(-.676f*t,bend+across[side]*width,
                    thickness[side]*Mathf.Sqrt(1f-t)+.031f*t*t);
            }
            const int strips=36;
            for (int side=0; side<across.Length; side++)
            {
                int next=(side+1)%across.Length;
                for (int i=0; i<strips-1; i++)
                {
                    float a=i/(float)strips, b=(i+1)/(float)strips;
                    blade.Quad(Edge(a,side),Edge(b,side),Edge(b,next),Edge(a,next),faces[side]);
                }
                float last=(strips-1)/(float)strips;
                blade.Triangle(Edge(last,side),Edge(1f,side),Edge(last,next),faces[side]);
                blade.Triangle(bladeRoot,Edge(0f,side),Edge(0f,next),back);
            }
            Attach(parent,"Long arched blade with a honed edge",blade,steel);
        }

        internal void Sickle(Transform parent)
        {
            MeshDraft wood = new MeshDraft();
            float[] levels = { -.158f, -.153f, -.143f, -.130f, -.103f, -.076f, -.046f, -.019f, -.005f, .006f };
            float[] widths = { .011f, .015f, .0195f, .020f, .0174f, .0167f, .0172f, .0194f, .019f, .015f };
            Color birch = FarmWorld.Hex(0xbb8b5a);
            BuildGrip(wood, levels, widths, birch);
            Attach(parent, "Shaped birch grip", wood, verticalWood);

            MeshDraft collar = new MeshDraft();
            BuildGrip(collar, new[] { -.005f, -.002f, .018f, .022f },
                new[] { .0182f, .0191f, .0181f, .0163f }, FarmWorld.Hex(0x595b53));
            Vector3 pin = new Vector3(.001f, -.013f, -.0184f);
            collar.Bicone(pin, -Vector3.forward * .0048f, .0052f, FarmWorld.Hex(0x7d7a6e));
            Attach(parent, "Iron ferrule and pin", collar, steel);
            Attach(parent, "Forged serrated blade", SickleBlade(), steel);
        }

        private static void BuildGrip(MeshDraft draft, float[] levels, float[] widths, Color color)
        {
            const int sides = 18;
            Vector3 Point(int ring, int side)
            {
                float angle = side * Mathf.PI * 2f / sides;
                float y = levels[ring], w = widths[ring];
                float drift = Mathf.Sin(y * 10f) * .012f;
                return new Vector3(drift + Mathf.Cos(angle) * w, y,
                    Mathf.Sin(angle) * w * .85f + drift * .2f);
            }
            for (int side = 0; side < sides; side++)
            {
                int next = (side + 1) % sides;
                draft.Triangle(Vector3.up * levels[0] + Vector3.left * .012f,
                    Point(0, side), Point(0, next), color * .77f);
                draft.Triangle(Vector3.up * levels[levels.Length - 1], Point(levels.Length - 1, next),
                    Point(levels.Length - 1, side), color * .82f);
                for (int ring = 0; ring < levels.Length - 1; ring++)
                {
                    Color tone = color * (.91f + .18f * WheatField.Noise(side, 161));
                    draft.Quad(Point(ring, next), Point(ring, side), Point(ring + 1, side), Point(ring + 1, next), tone);
                }
            }
        }

        private static MeshDraft SickleBlade()
        {
            Vector2[] shape =
            {
                new Vector2(0, .011f), new Vector2(.011f, .052f), new Vector2(.012f, .093f),
                new Vector2(-.008f, .142f), new Vector2(-.049f, .184f), new Vector2(-.101f, .202f),
                new Vector2(-.155f, .193f), new Vector2(-.202f, .167f), new Vector2(-.237f, .130f),
                new Vector2(-.248f, .116f)
            };
            float[] bladeWidth = { .019f, .021f, .027f, .030f, .0325f, .032f, .026f, .019f, .008f, .0008f };
            Color forged = FarmWorld.Hex(0x78878c), innerEdge = FarmWorld.Hex(0xbbc5c6);
            int steps = (shape.Length - 1) * 13;
            const int faces = 6;
            float[] bevel = { -.42f, -.39f, .36f, .59f, .34f, -.38f };
            float[] thickness = { 0f, -.49f, -.50f, 0f, .49f, .49f };
            MeshDraft blade = new MeshDraft();

            Vector2 Sample(float normalized)
            {
                float at = Mathf.Clamp01(normalized) * (shape.Length - 1);
                int section = Mathf.Min(shape.Length - 2, Mathf.FloorToInt(at));
                float t = at - section;
                Vector2 a = shape[Mathf.Max(0, section - 1)], b = shape[section], c = shape[section + 1];
                Vector2 d = shape[Mathf.Min(shape.Length - 1, section + 2)];
                return (2 * b + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t
                    + (-a + 3 * b - 3 * c + d) * t * t * t) * .5f;
            }

            Vector3 Point(int row, int face)
            {
                float fraction = row / (float)steps;
                Vector2 point = Sample(fraction);
                Vector2 tangent = (Sample(fraction + .004f) - Sample(fraction - .004f)).normalized;
                Vector2 normal = new Vector2(-tangent.y, tangent.x);
                float index = fraction * (bladeWidth.Length - 1);
                int segment = Mathf.Min(bladeWidth.Length - 2, Mathf.FloorToInt(index));
                float width = Mathf.Lerp(bladeWidth[segment], bladeWidth[segment + 1], index - segment);
                float metal = Mathf.Lerp(.0054f, .0011f, fraction * fraction);
                float tooth = face == 3 && fraction > .22f && fraction < .89f && row % 3 == 1 ? .0013f : 0f;
                point += normal * (width * bevel[face] - tooth);
                float z = -.0045f + .015f * Mathf.Sin(fraction * 1.39f) + thickness[face] * metal;
                return new Vector3(point.x, point.y, z);
            }

            for (int face = 0; face < faces; face++)
            {
                int next = (face + 1) % faces;
                for (int row = 0; row < steps; row++)
                {
                    Color value = face == 2 || face == 3 ? innerEdge : face == 0 ? forged * .84f : forged;
                    blade.Quad(Point(row, face), Point(row, next), Point(row + 1, next), Point(row + 1, face),
                        value * (.96f + WheatField.Noise(row, 167) * .09f));
                }
                if (face >= 1 && face < faces - 1)
                {
                    blade.Triangle(Point(0, 0), Point(0, face + 1), Point(0, face), forged);
                    blade.Triangle(Point(steps, 0), Point(steps, face), Point(steps, face + 1), innerEdge);
                }
            }
            return blade;
        }

        private static Transform Part(Transform parent, string name, Vector3 at)
        {
            Transform part = new GameObject(name).transform;
            part.SetParent(parent, false);
            part.localPosition = at;
            return part;
        }

        private static void Attach(Transform parent, string name, MeshDraft draft, Material material)
        {
            Transform part = Part(parent, name, Vector3.zero);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = draft.Create(name);
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
