using System.Collections.Generic;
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
                Transform rail = ShapedBarnTimber(ladder, "Worn ash ladder rail", (foot + tip) * .5f + sideOffset,
                    new Vector3(.105f,Vector3.Distance(foot,tip),.101f), Hex(0xb79266), BuildingFinish.BarnWood,true);
                rail.localRotation = Quaternion.FromToRotation(Vector3.up,tangent);
                Box(ladder, "Iron floor shoe", foot + sideOffset + Vector3.up*.067f,
                    new Vector3(.116f,.134f,.119f), BarnIron);
                Beam(ladder, "Ladder mounting strap", lip+sideOffset-Vector3.up*.11f,
                    lip+sideOffset-Vector3.up*.11f-Vector3.forward*.21f,.047f,BarnIron);
            }
            for (int i = 0; i < 10; i++)
            {
                Vector3 tread = Vector3.Lerp(foot, lip, (i + .83f) / 10f);
                ShapedBarnTimber(ladder, "Ash ladder rung", tread, new Vector3(.85f,.067f,.092f),
                    Color.Lerp(BarnBoards, Hex(0xc9a676), WheatField.Noise(i, 541)*.62f), BuildingFinish.BarnWood,true);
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
                ShapedBarnTimber(barn,"Ladder landing newel",new Vector3(LadderX+side*.56f,LoftSurface+.50f,LoftEdge-.08f),
                    new Vector3(.146f,1.04f,.16f),BarnTimber,BuildingFinish.BarnWood,true);
        }

        private void LoftGuardRail(Transform barn,float from,float to)
        {
            float span = to - from, x = (from+to)*.5f;
            float z = LoftEdge-.08f;
            foreach (float y in new[] {.35f,.83f})
                ShapedBarnTimber(barn,"Weathered hayloft guard board",new Vector3(x,LoftSurface+y,z+.026f),
                    new Vector3(span,.133f,.056f),BarnBoards,BuildingFinish.BarnWood);
            int posts = Mathf.CeilToInt(span / 1.5f);
            for (int i=0;i<=posts;i++)
            {
                float post = Mathf.Lerp(from,to,i/(float)posts);
                ShapedBarnTimber(barn,"Guard rail post",new Vector3(post,LoftSurface+.48f,z-.032f),
                    new Vector3(.112f,.96f,.118f),BarnTimber,BuildingFinish.BarnWood);
                foreach (float y in new[] {.35f,.83f})
                    BarnFastener(barn,new Vector3(post,LoftSurface+y,z+.057f),.021f);
            }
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
            var baleShapes = new Mesh[7];
            for (int shape = 0; shape < baleShapes.Length; shape++)
                baleShapes[shape] = LoftBaleMesh(shape);
            Color[] strawTints = { Color.white, Hex(0xebdfc8), Hex(0xf2eee3), Hex(0xf9e8ca) };
            int baleIndex = 0;
            void StackBale(Vector3 position)
            {
                int index = baleIndex++;
                position.y *= .955f;
                Transform item = Group(loft,"Straw bale with two hemp ties",position);
                item.localRotation = Quaternion.Euler(0,(WheatField.Noise(index,432)-.5f)*9f,0);
                item.gameObject.AddComponent<MeshFilter>().sharedMesh = baleShapes[(index*5+index/7)%baleShapes.Length];
                item.gameObject.AddComponent<MeshRenderer>();
                int tint = Mathf.FloorToInt(WheatField.Noise(index,435) * strawTints.Length);
                Paint(item,strawTints[Mathf.Min(tint,strawTints.Length-1)],BuildingFinish.BaledStraw,true);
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
            ShapedBarnTimber(seat,"Scuffed bench seat",Vector3.up*.49f,new Vector3(.59f,.087f,1.65f),
                Hex(0x9a734a),BuildingFinish.BarnWood,true);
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

        private static Mesh LoftBaleMesh(int shape)
        {
            var straw = new MeshDraft();
            Color dry = Hex(0xc6a575), shade = Hex(0xa18558), fiber = Hex(0xe4c18b), tie = Hex(0x8e7048);
            const int sectors = 36;
            const float fullTurn = 2f*Mathf.PI;
            int seed = 919 + shape * 137;
            float phase = WheatField.Noise(shape,804) * fullTurn;
            float length = Mathf.Lerp(.654f,.693f,WheatField.Noise(shape,807));
            float width = Mathf.Lerp(.367f,.386f,WheatField.Noise(shape,811));
            float height = Mathf.Lerp(.235f,.249f,WheatField.Noise(shape,817));
            float leftTie = -.393f + (WheatField.Noise(shape,819)-.5f)*.037f;
            float rightTie = .386f + (WheatField.Noise(shape,823)-.5f)*.045f;
            float Fold(float distance) => Mathf.Exp(-Mathf.Pow(distance/.041f,2f));
            float BandX(float x, float angle) => x + .012f * Mathf.Sin(angle + phase + x);
            Color StrawTone(Vector3 p)
            {
                float patches = Mathf.PerlinNoise(p.x*10f+p.z*4f+seed*.014f,p.y*12f+p.z*3f);
                float angle = Mathf.Atan2(p.z,p.y-.245f);
                float press = Fold(p.x-BandX(leftTie,angle)) + Fold(p.x-BandX(rightTie,angle));
                return Color.Lerp(dry,shade,.09f+patches*.43f+press*.28f);
            }

            Vector3 Body(float x, float angle)
            {
                float cy = Mathf.Cos(angle), cz = Mathf.Sin(angle);
                float power = 5.2f + Mathf.Cos(x*9f+phase)*.68f;
                float square = Mathf.Pow(Mathf.Pow(Mathf.Abs(cy),power)+Mathf.Pow(Mathf.Abs(cz),power),-1f/power);
                float press = Fold(x-BandX(leftTie,angle)) + Fold(x-BandX(rightTie,angle));
                float end = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(length-.103f,length,Mathf.Abs(x)));
                float shapeNoise = .030f*Mathf.Sin(3f*angle + phase + 12f*x) +
                    .016f*Mathf.Sin(7f*angle - phase + 23f*x) + .022f*Mathf.Cos(5f*angle + 15f*x);
                float bulge = 1f-.095f*press-.15f*end+shapeNoise;
                float y = .245f + cy*height*square*bulge + .009f*Mathf.Sin(5f*x+phase);
                float z = cz*width*square*bulge + .014f*Mathf.Cos(4f*x-phase);
                float fray = end*.015f*Mathf.Sin(7f*angle+phase) * Mathf.Cos(4f*angle+x);
                return new Vector3(x+fray,Mathf.Max(.006f,y),z);
            }

            float[] rows = { -length,-length+.027f,-.572f,leftTie-.072f,leftTie-.034f,leftTie,leftTie+.034f,
                leftTie+.068f,-.21f,-.105f,0f,.105f,.21f,rightTie-.068f,rightTie-.034f,rightTie,
                rightTie+.034f,rightTie+.068f,.569f,length-.028f,length };
            var shell = new Vector3[rows.Length,sectors];
            for (int row = 0; row < rows.Length; row++)
                for (int i = 0; i < sectors; i++)
                    shell[row,i] = Body(rows[row],fullTurn*i/sectors);
            for (int row = 0; row < rows.Length-1; row++)
            {
                for (int i = 0; i < sectors; i++)
                {
                    int next = (i+1)%sectors;
                    Vector3 a = shell[row,i], b = shell[row,next], c = shell[row+1,next], d = shell[row+1,i];
                    straw.Quad(a,b,c,d,StrawTone(a),StrawTone(b),StrawTone(c),StrawTone(d));
                }
            }

            Vector3 EndPoint(int side,float angle,float radius)
            {
                Vector3 p = Body(side*length,angle);
                float dome = (1f-radius)*(.024f + radius*.018f*Mathf.Sin(4f*angle+phase));
                return new Vector3(Mathf.Lerp(side*length,p.x,radius)+side*dome,
                    Mathf.Lerp(.245f,p.y,radius),p.z*radius);
            }

            foreach (int side in new[] {-1,1})
            {
                float[] bands = {.32f,.65f,.84f,1f};
                for (int i = 0; i < sectors; i++)
                {
                    float angleA = fullTurn*i/sectors, angleB = fullTurn*(i+1)/sectors;
                    Vector3 a = EndPoint(side,angleA,bands[0]), b = EndPoint(side,angleB,bands[0]);
                    Vector3 center = EndPoint(side,0,0);
                    if (side > 0) straw.Triangle(center,a,b,StrawTone(center),StrawTone(a),StrawTone(b));
                    else straw.Triangle(center,b,a,StrawTone(center),StrawTone(b),StrawTone(a));
                    for (int band = 1; band < bands.Length; band++)
                    {
                        Vector3 outerA = EndPoint(side,angleA,bands[band]), outerB = EndPoint(side,angleB,bands[band]);
                        if (side > 0) straw.Quad(a,outerA,outerB,b,StrawTone(a),StrawTone(outerA),StrawTone(outerB),StrawTone(b));
                        else straw.Quad(a,b,outerB,outerA,StrawTone(a),StrawTone(b),StrawTone(outerB),StrawTone(outerA));
                        a = outerA;
                        b = outerB;
                    }
                }
            }
            int pressedSurfaceVertices = straw.VertexCount;
            foreach (int side in new[] {-1,1})
            {
                for (int i = 0; i < 290; i++)
                {
                    float angle = fullTurn*WheatField.Noise(i,seed+43+side);
                    float radius = Mathf.Lerp(.08f,.995f,Mathf.Sqrt(WheatField.Noise(i,seed+47+side)));
                    Vector3 point = EndPoint(side,angle,radius) + Vector3.right*side*.006f;
                    float stem = WheatField.Noise(i,seed+55);
                    Vector3 stemDirection = new Vector3(side*(.002f+stem*.013f),.021f+stem*.043f,
                        .13f*(WheatField.Noise(i,seed+57)-.5f));
                    straw.Bicone(point,stemDirection,.0010f+stem*.00125f,Color.Lerp(dry,fiber,stem));
                }
            }

            for (int i = 0; i < 760; i++)
            {
                float x = Mathf.Lerp(-length+.009f,length-.009f,WheatField.Noise(i,seed+5));
                float angle = Mathf.Lerp(-2.01f,2.01f,WheatField.Noise(i,seed+11));
                float lengthBias = WheatField.Noise(i,seed+13);
                Vector3 rise = new Vector3(0,Mathf.Cos(angle),Mathf.Sin(angle));
                Vector3 point = Body(x,angle) + rise*.0045f;
                float dx = Mathf.Lerp(.018f,.117f,lengthBias)*(i%2 == 0 ? 1f : -1f);
                float bend = (WheatField.Noise(i,seed+17)-.5f)*.28f;
                Vector3 tangent = Body(Mathf.Clamp(x+dx,-length,length),angle+bend)-point;
                straw.Bicone(point,tangent+rise*Mathf.Lerp(.004f,.038f,lengthBias*lengthBias),
                    .0010f+lengthBias*.00130f,Color.Lerp(dry,fiber,WheatField.Noise(i,seed+31)));
            }

            foreach (float x in new[] {leftTie,rightTie})
            {
                Vector3 Twine(float t)
                {
                    float angle = t*fullTurn;
                    return Body(BandX(x,angle),angle) + new Vector3(0,Mathf.Cos(angle),Mathf.Sin(angle))*.012f;
                }
                straw.Tube(Twine,t=>Vector2.one*.0068f,Vector3.right,56,7,tie,true);
                float knotAt = x < 0f ? .029f : .938f;
                Vector3 knot = Twine(knotAt);
                straw.Tube(t=>knot+new Vector3(.010f*Mathf.Sin(t*fullTurn),.006f+.008f*Mathf.Cos(t*fullTurn),.027f*(t-.5f)),
                    t=>Vector2.one*.0087f,Vector3.forward,9,7,tie);
                foreach (float side in new[] {-1f,1f})
                    straw.Tube(t=>knot+new Vector3(side*t*.059f,.035f*Mathf.Sin(t*2.35f),side*t*t*.033f),
                        t=>Vector2.one*Mathf.Lerp(.005f,.0013f,t),Vector3.forward,8,6,tie);
            }
            Mesh mesh = straw.Create("Pressed hay with loose stalks and recessed twine");
            Vector3[] normals = mesh.normals;
            Vector3[] points = mesh.vertices;
            var directions = new Dictionary<Vector3Int,Vector3>();
            Vector3Int SeamKey(int i) => Vector3Int.RoundToInt(points[i]*100000f);
            for (int i = 0; i < pressedSurfaceVertices; i++)
            {
                Vector3Int key = SeamKey(i);
                directions.TryGetValue(key,out Vector3 direction);
                directions[key] = direction+normals[i];
            }
            for (int i = 0; i < pressedSurfaceVertices; i++)
                normals[i] = directions[SeamKey(i)].normalized;
            mesh.normals = normals;
            return mesh;
        }
    }
}
