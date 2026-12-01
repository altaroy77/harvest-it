using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmLadder
    {
        private readonly Vector3 crest;
        private readonly float rise, landing;
        internal Vector3 Lower { get; }
        internal Vector3 Upper { get; }
        internal float Length => rise + landing;
        internal float MidHeight => (Lower.y + Upper.y) * .5f;

        internal FarmLadder(Vector3 lower, Vector3 crest, Vector3 upper)
        {
            Lower = lower;
            this.crest = crest;
            Upper = upper;
            rise = Vector3.Distance(lower, crest);
            landing = Vector3.Distance(crest, upper);
        }

        internal bool CanReach(Vector3 feet)
        {
            Vector3 offset = feet - (feet.y >= MidHeight ? Upper : Lower);
            return Mathf.Abs(offset.y) < .35f && offset.x * offset.x + offset.z * offset.z < 1.29f * 1.29f;
        }

        internal Vector3 At(float distance) => distance <= rise
            ? Vector3.Lerp(Lower, crest, distance / rise)
            : Vector3.Lerp(crest, Upper, (distance - rise) / landing);
    }

    internal sealed partial class FarmWorld
    {
        private const float LoftEdge = -1.45f, LoftSurface = 3.26f, LadderX = -6.62f;
        private float LoftY => barnFloorY - FarmPlan.BarnFloor + LoftSurface;
        internal FarmLadder LoftLadder { get; private set; }

        internal bool IsOnLoft(Vector3 feet) => IsOverLoft(feet) && feet.y >= LoftY - .15f;

        private static bool IsOverLoft(Vector3 position)
        {
            Vector3 local = position - FarmPlan.Barn;
            return local.x > FarmPlan.BarnLeft && local.x < FarmPlan.BarnRight
                && local.z > FarmPlan.BarnBack && local.z < LoftEdge;
        }

        private void BuildLoftLadder(Transform barn)
        {
            Vector3 foot = new Vector3(LadderX, FarmPlan.BarnFloor, LoftEdge + .78f);
            Vector3 lip = new Vector3(LadderX, LoftSurface, LoftEdge + .048f);
            Vector3 tangent = (lip - foot).normalized;
            Vector3 tip = lip + tangent * .92f;
            LoftLadder = new FarmLadder(barn.TransformPoint(foot + new Vector3(0,.08f,.43f)),
                barn.TransformPoint(lip + new Vector3(0,.064f,.42f)),
                barn.TransformPoint(lip + new Vector3(0,.064f,-.89f)));

            var ladder = Group(barn, "Ash ladder to the hayloft", Vector3.zero);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 sideOffset = Vector3.right * (side * .42f);
                Transform rail = BuildingBox(ladder, "Worn ash ladder rail", (foot + tip) * .5f + sideOffset,
                    new Vector3(.105f,Vector3.Distance(foot,tip),.101f), Hex(0xb79266), BuildingFinish.Timber,true);
                rail.localRotation = Quaternion.FromToRotation(Vector3.up,tangent);
                Box(ladder, "Iron floor shoe", foot + sideOffset + Vector3.up*.067f,
                    new Vector3(.116f,.134f,.119f), BarnIron);
                Beam(ladder, "Ladder mounting strap", lip+sideOffset-Vector3.up*.11f,
                    lip+sideOffset-Vector3.up*.11f-Vector3.forward*.21f,.047f,BarnIron);
            }
            for (int i = 0; i < 10; i++)
            {
                Vector3 tread = Vector3.Lerp(foot, lip, (i + .83f) / 10f);
                BuildingBox(ladder, "Ash ladder rung", tread, new Vector3(.85f,.067f,.092f),
                    Color.Lerp(BarnBoards, Hex(0xc9a676), WheatField.Noise(i, 541)*.62f), BuildingFinish.Timber,true);
                foreach (float x in new[] { -.452f, .452f })
                    Box(ladder,"End pin",tread+Vector3.right*x,new Vector3(.046f,.050f,.060f),BarnTimber);
            }
            Action(barn,"Reach the foot of the loft ladder",Vector3.Lerp(foot,lip,.32f)+Vector3.forward*.061f,
                new Vector3(.94f,2.52f,.87f),FarmAction.Ladder);
            Action(barn,"Reach the loft ladder from above",lip+new Vector3(0,.86f,-.21f),
                new Vector3(.90f,1.66f,.49f),FarmAction.Ladder);

            LoftGuardRail(barn,FarmPlan.BarnLeft+.17f,LadderX-.56f);
            LoftGuardRail(barn,LadderX+.56f,FarmPlan.BarnRight-.17f);
            foreach (float side in new[] {-1f,1f})
                BuildingBox(barn,"Ladder landing newel",new Vector3(LadderX+side*.56f,LoftSurface+.50f,LoftEdge-.08f),
                    new Vector3(.146f,1.04f,.16f),BarnTimber,BuildingFinish.Timber,true);
        }

        private void LoftGuardRail(Transform barn,float from,float to)
        {
            float span = to - from, x = (from+to)*.5f;
            float z = LoftEdge-.08f;
            foreach (float y in new[] {.35f,.83f})
                BuildingBox(barn,"Weathered hayloft guard board",new Vector3(x,LoftSurface+y,z),
                    new Vector3(span,.133f,.09f),BarnBoards,BuildingFinish.Timber);
            int posts = Mathf.CeilToInt(span / 1.5f);
            for (int i=0;i<=posts;i++)
                BuildingBox(barn,"Guard rail post",new Vector3(Mathf.Lerp(from,to,i/(float)posts),LoftSurface+.48f,z),
                    new Vector3(.112f,.96f,.135f),BarnTimber,BuildingFinish.Timber);
            var guard = Group(barn,"Loft edge collision",new Vector3(x,LoftSurface+.54f,z));
            guard.gameObject.AddComponent<BoxCollider>().size = new Vector3(span,1.08f,.116f);
        }

        private void FurnishLoft(Transform barn)
        {
            var loft = Group(barn,"Hayloft and old rest corner",Vector3.up*LoftSurface);
            var rearStack = new[] {
                new Vector3(-2.87f,0,-8.19f), new Vector3(-1.30f,0,-8.19f),
                new Vector3(.30f,0,-8.12f), new Vector3(1.86f,0,-8.13f),
                new Vector3(-2.32f,.50f,-8.17f), new Vector3(-.72f,.50f,-8.15f),
                new Vector3(1.11f,.50f,-8.12f), new Vector3(1.98f,0,-7.16f)
            };
            Mesh bale = LoftBaleMesh();
            Color[] strawTints = { Color.white, Hex(0xe4ddca), Hex(0xf0f0de), Hex(0xf4e4cc) };
            int baleIndex = 0;
            void StackBale(Vector3 position)
            {
                int index = baleIndex++;
                Transform item = Group(loft,"Straw bale with two hemp ties",position);
                item.localRotation = Quaternion.Euler(0,(WheatField.Noise(index,432)-.5f)*9f,0);
                item.gameObject.AddComponent<MeshFilter>().sharedMesh = bale;
                item.gameObject.AddComponent<MeshRenderer>();
                int tint = Mathf.FloorToInt(WheatField.Noise(index,435) * strawTints.Length);
                Paint(item,strawTints[Mathf.Min(tint,strawTints.Length-1)],BuildingFinish.BarnCloth,true);
                var collider = item.gameObject.AddComponent<BoxCollider>();
                collider.center = Vector3.up*.25f;
                collider.size = new Vector3(1.41f,.50f,.79f);
            }

            foreach (Vector3 position in rearStack)
                StackBale(position);
            for (int row = 0; row < 5; row++)
            {
                float z = -6.17f + row * .91f;
                StackBale(new Vector3(.23f,0,z));
                StackBale(new Vector3(1.80f,0,z));
                StackBale(new Vector3(row % 2 == 0 ? 1.00f : 1.07f,.50f,z));
            }
            StackBale(new Vector3(.93f,1.00f,-5.24f));
            StackBale(new Vector3(1.04f,1.00f,-4.33f));
            for (int row = 0; row < 3; row++)
            {
                float z = -5.38f + row * .91f;
                StackBale(new Vector3(-9.57f,0,z));
                StackBale(new Vector3(-9.50f,.50f,z));
            }

            var fallen = new MeshDraft();
            int strandIndex = 0;
            void ScatterStraw(int count, float left, float right, float back, float front)
            {
                for (int strand = 0; strand < count; strand++)
                {
                    int i = strandIndex++;
                    var basePoint = new Vector3(Mathf.Lerp(left,right,WheatField.Noise(i,867)),.009f,
                        Mathf.Lerp(back,front,WheatField.Noise(i,869)));
                    var stem = new Vector3(.22f*(WheatField.Noise(i,877)-.5f),.002f,
                        .24f*(WheatField.Noise(i,881)-.5f));
                    fallen.Bicone(basePoint,stem,.003f,
                        Color.Lerp(Hex(0xc39c56),Hex(0x9e7848),WheatField.Noise(i,885)));
                }
            }
            ScatterStraw(94,-3.48f,2.52f,-7.76f,-6.49f);
            ScatterStraw(125,-1.15f,2.48f,-6.77f,-1.89f);
            ScatterStraw(64,-10.34f,-8.12f,-5.92f,-2.91f);
            ColoredMesh(loft,"Loose strands beneath the bales",fallen);

            var seat = Group(loft,"David's bench beneath the loft window",new Vector3(-9.66f,0,-7.64f));
            BuildingBox(seat,"Scuffed bench seat",Vector3.up*.49f,new Vector3(.59f,.087f,1.65f),
                Hex(0x9a734a),BuildingFinish.Timber,true);
            foreach (float z in new[] { -.64f, .64f })
                BuildingBox(seat,"Bench trestle",new Vector3(0,.227f,z),new Vector3(.48f,.45f,.12f),
                    BarnTimber,BuildingFinish.Timber,true);
            BuildingBox(seat,"Bench stretcher",new Vector3(-.071f,.219f,0),new Vector3(.077f,.092f,1.30f),
                BarnTimber,BuildingFinish.Timber);
            Color enamel = Hex(0x889a81);
            Primitive(PrimitiveType.Cylinder,seat,"Old enamel cup",new Vector3(-.038f,.589f,-.55f),
                new Vector3(.110f,.054f,.110f),enamel);
            Primitive(PrimitiveType.Cylinder,seat,"Dark enamel cup interior",new Vector3(-.038f,.641f,-.55f),
                new Vector3(.088f,.003f,.088f),Hex(0x455448));
            var small = new MeshDraft();
            small.Tube(t => new Vector3(.011f+Mathf.Sin(Mathf.PI*t)*.042f,.589f+Mathf.Cos(Mathf.PI*t)*.034f,-.55f),
                t=>Vector2.one*.009f,Vector3.forward,9,6,enamel);
            ColoredMesh(seat,"Cup handle",small);

            DressDavidCorner(loft,seat);
            DressBarnLoftStorage(loft);

            BuildBarnHayfork(loft,new Vector3(-4.81f,.014f,-8.62f));
        }

        private static Mesh LoftBaleMesh()
        {
            var straw = new MeshDraft();
            Color dry = Hex(0xc09f67), shade = Hex(0x7d623f), tie = Hex(0x88724f);
            Vector2[] edge = {
                new Vector2(-.30f,.006f), new Vector2(.30f,.006f), new Vector2(.395f,.085f),
                new Vector2(.395f,.415f), new Vector2(.30f,.50f), new Vector2(-.30f,.50f),
                new Vector2(-.395f,.415f), new Vector2(-.395f,.085f)
            };
            Vector3 Corner(int ring,int i)
            {
                Vector2 v = edge[i];
                float x = ring < 2 ? -.705f : .705f;
                if (ring == 1 || ring == 2)
                    return new Vector3(x*.92f,v.y,v.x);
                return new Vector3(x,Mathf.Lerp(.25f,v.y,.81f),v.x*.84f);
            }
            for (int i=0;i<edge.Length;i++)
            {
                int next = (i+1)%edge.Length;
                Color tone = Color.Lerp(dry,shade,WheatField.Noise(i,35)*.37f);
                straw.Triangle(new Vector3(-.705f,.25f,0),Corner(0,i),Corner(0,next),tone*.97f);
                straw.Triangle(new Vector3(.705f,.25f,0),Corner(3,next),Corner(3,i),tone*.97f);
                for (int ring=0;ring<3;ring++)
                    straw.Quad(Corner(ring,next),Corner(ring,i),Corner(ring+1,i),Corner(ring+1,next),tone);
            }
            for (int i=0;i<280;i++)
            {
                float x = Mathf.Lerp(-.64f,.64f,WheatField.Noise(i,13));
                float z = Mathf.Lerp(-.28f,.28f,WheatField.Noise(i,71));
                Color tone = Color.Lerp(dry,shade,WheatField.Noise(i,39)*.75f);
                straw.Bicone(new Vector3(x,.504f,z),new Vector3(.098f,.006f,(WheatField.Noise(i,55)-.50f)*.075f),.006f,tone);
                float y = Mathf.Lerp(.11f,.40f,WheatField.Noise(i,95));
                straw.Bicone(new Vector3(x,y,i%2==0?-.397f:.397f),new Vector3(.087f,.011f,.006f),.005f,tone);
                straw.Bicone(new Vector3(i%2==0?-.706f:.706f,y,z*.81f),
                    new Vector3(.005f,(WheatField.Noise(i,77)-.5f)*.075f,.052f),.005f,tone);
            }
            foreach (float x in new[] { -.40f,.40f })
                for (int i=0;i<edge.Length;i++)
                {
                    Vector2 a = edge[i]*1.018f, b = edge[(i+1)%edge.Length]*1.018f;
                    straw.Tube(t=>new Vector3(x,Mathf.Lerp(a.y,b.y,t),Mathf.Lerp(a.x,b.x,t)),
                        t=>Vector2.one*.012f,Vector3.right,1,6,tie);
                }
            return straw.Create("Bound straw and raised fibers");
        }
    }
}
