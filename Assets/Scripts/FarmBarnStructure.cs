using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private static readonly Color BarnInnerBoard = Hex(0xa18562);
        private static readonly Color BarnOldWood = Hex(0x6f5842);
        private static readonly Color BarnRepairWood = Hex(0xb1946e);

        private Transform ShapedBarnTimber(Transform parent, string name, Vector3 at, Vector3 size,
            Color tint, BuildingFinish finish, bool solid = false, float edgeWear = 1f)
        {
            // Work in metres so the worn edges stay the same size on a long beam and a short cleat.
            int axis = size.x > size.y && size.x > size.z ? 0 : size.y > size.z ? 1 : 2;
            float halfLength = size[axis] * .5f;
            float halfA = size[(axis + 1) % 3] * .5f;
            float halfB = size[(axis + 2) % 3] * .5f;
            float chamfer = Mathf.Min(.016f, Mathf.Min(halfA, halfB) * .35f) * edgeWear;
            int seed = Mathf.RoundToInt((at.x * 17.37f + at.y * 41.19f + at.z * 68.21f) * 157f);
            var profile = new Vector2[8];
            var draft = new MeshDraft();
            float[] sections = { 0f, .022f, .18f, .34f, .59f, .81f, .97f, 1f };
            Vector3[,] rim = new Vector3[sections.Length, profile.Length];
            Vector3 Point(float length, float a, float b)
            {
                Vector3 p = Vector3.zero;
                p[axis] = length / size[axis];
                p[(axis+1)%3] = a / size[(axis+1)%3];
                p[(axis+2)%3] = b / size[(axis+2)%3];
                return p;
            }
            for (int section = 0; section < sections.Length; section++)
            {
                float t = sections[section];
                float cupping = Mathf.Sin(t * Mathf.PI);
                float a = halfA - (WheatField.Noise(section,seed+21) * .49f + .11f) * chamfer;
                float b = halfB - (WheatField.Noise(section,seed+37) * .49f + .11f) * chamfer;
                float span = Mathf.Lerp(-halfLength,halfLength,t);
                float bowA = (WheatField.Noise(0,seed+45)-.5f) * chamfer * cupping;
                float bowB = (WheatField.Noise(0,seed+52)-.5f) * chamfer * cupping;
                float c0 = chamfer * (.55f + WheatField.Noise(section,seed+75) * .78f);
                float c1 = chamfer * (.55f + WheatField.Noise(section,seed+76) * .78f);
                float c2 = chamfer * (.55f + WheatField.Noise(section,seed+77) * .78f);
                float c3 = chamfer * (.55f + WheatField.Noise(section,seed+78) * .78f);
                profile[0] = new Vector2(-a+c0,-b);
                profile[1] = new Vector2(a-c1,-b);
                profile[2] = new Vector2(a,-b+c1);
                profile[3] = new Vector2(a,b-c2);
                profile[4] = new Vector2(a-c2,b);
                profile[5] = new Vector2(-a+c3,b);
                profile[6] = new Vector2(-a,b-c3);
                profile[7] = new Vector2(-a,-b+c0);
                for (int i = 0; i < profile.Length; i++)
                    rim[section,i] = Point(span,profile[i].x+bowA,profile[i].y+bowB);
            }
            int last = sections.Length-1;
            for (int i = 0; i < profile.Length; i++)
            {
                int next = (i+1) % profile.Length;
                for (int section = 0; section < last; section++)
                    draft.Quad(rim[section,i],rim[section,next],rim[section+1,next],rim[section+1,i],Color.white);
                draft.Triangle(Point(-halfLength,0,0),rim[0,next],rim[0,i],Color.white);
                draft.Triangle(Point(halfLength,0,0),rim[last,i],rim[last,next],Color.white);
            }
            Transform timber = ColoredMesh(parent,name,draft);
            if (solid)
                timber.gameObject.AddComponent<BoxCollider>();
            timber.localPosition = at;
            timber.localScale = size;
            Paint(timber,tint,finish,quietWoodGrain:true);
            return timber;
        }

        private Transform BarnBeam(Transform parent,string name,Vector3 start,Vector3 end,float thickness,
            Color tint,BuildingFinish finish = BuildingFinish.BarnWood)
        {
            Vector3 axis = end - start;
            Transform beam = ShapedBarnTimber(parent,name,(start + end)*.5f,
                new Vector3(thickness,axis.magnitude,thickness),tint,finish);
            beam.localRotation = Quaternion.FromToRotation(Vector3.up,axis);
            return beam;
        }

        private void BarnDecking(Transform parent,float left,float right,float back,float front,float top,
            float thickness,int courses,int seed)
        {
            float pitch = (right-left)/courses;
            float depth = front-back;
            BuildingBox(parent,"Tongues below the wooden floorboard joints",
                new Vector3((left+right)*.5f,top-.014f,(back+front)*.5f),
                new Vector3(right-left-.012f,.008f,depth-.012f),Hex(0x513f30),BuildingFinish.BarnWood);
            int pieces = depth > 7f ? 4 : 2;
            for (int i = 0; i < courses; i++)
            {
                float x = left + (i+.5f)*pitch;
                float start = back;
                for (int j = 0; j < pieces; j++)
                {
                    int key = i*5+j;
                    float end = j == pieces-1 ? front : back + depth/pieces*
                        (j+1+(WheatField.Noise(key,seed+7)-.5f)*.61f);
                    float tone = .18f + WheatField.Noise(key,seed)*.52f;
                    Color wood = Color.Lerp(BarnBoards,BarnOldWood,tone);
                    bool replacement = (i >= 8 && i <= 10 && j == pieces-1) || (i == 31 && j == 1);
                    ShapedBarnTimber(parent,replacement ? "Replacement floorboard" : "Staggered floorboard",
                        new Vector3(x,top-thickness*.5f,(start+end)*.5f),
                        new Vector3(pitch-.006f,thickness,end-start-.006f),
                        replacement ? Color.Lerp(wood,BarnRepairWood,.67f) : wood,BuildingFinish.BarnWood,edgeWear:.25f);
                    start = end;
                }
            }
        }

        private void BarnGateHanger(Transform leaf,float x)
        {
            float rail = BarnGateHeight - FarmPlan.BarnFloor - .044f + .043f;
            BuildingBox(leaf,"Forged roller strap",new Vector3(x,rail-.163f,.131f),
                new Vector3(.105f,.361f,.030f),BarnIron,BuildingFinish.BarnIron);
            Transform wheel = Primitive(PrimitiveType.Cylinder,leaf,"Sliding-door roller",
                new Vector3(x,rail+.029f,.185f),new Vector3(.157f,.024f,.157f),BarnIron).transform;
            wheel.localRotation = Quaternion.Euler(90f,0f,0f);
            Paint(wheel,Hex(0x56514a),BuildingFinish.BarnIron);
            foreach (float y in new[] {rail-.07f,rail-.228f})
                Box(leaf,"Door strap rivet",new Vector3(x,y,.152f),new Vector3(.037f,.034f,.015f),Hex(0x786a54));
        }

        private void BarnGateCrossbrace(Transform leaf, float width, float y)
        {
            const float plank = .095f, face = .101f;
            Vector3 a = new Vector3(-width*.45f,y,face), b = new Vector3(width*.45f,y+1.43f,face);
            Vector3 c = new Vector3(width*.45f,y,face), d = new Vector3(-width*.45f,y+1.43f,face);
            Vector3 crossing = (a+b)*.5f;
            Vector3 across = (d-c).normalized;
            float shoulder = (plank*.5f+.004f)/Vector3.Cross((b-a).normalized,across).magnitude;
            BarnBeam(leaf,"Continuous half-lapped gate brace",a,b,plank,BarnTrim,BuildingFinish.BarnPaint);
            BarnBeam(leaf,"Lower shoulder of the gate lap",c,crossing-across*shoulder,plank,BarnTrim,BuildingFinish.BarnPaint);
            BarnBeam(leaf,"Upper shoulder of the gate lap",crossing+across*shoulder,d,plank,BarnTrim,BuildingFinish.BarnPaint);
            foreach (Vector3 peg in new[] { crossing,Vector3.Lerp(a,b,.055f),Vector3.Lerp(a,b,.945f),
                Vector3.Lerp(c,d,.055f),Vector3.Lerp(c,d,.945f) })
                BarnFastener(leaf,peg+Vector3.forward*.047f,.012f);
        }

        private void BarnShingleCourses(Transform slope, int side, float span, float depth)
        {
            const int courses = 22;
            float pitch = span/courses;
            var roof = new MeshDraft();
            Color weathered = Hex(0x544f47), faded = Hex(0x655f53);
            for (int course = 0; course < courses; course++)
            {
                float begin = course * pitch;
                float z = -depth*.50f+.004f;
                float end = depth*.50f-.004f;
                int piece = 0;
                while (z < end-.015f)
                {
                    int seed = course*79 + piece++;
                    int salt = 840 + side*29;
                    float target = z + Mathf.Lerp(.205f,.425f,WheatField.Noise(seed,salt));
                    float next = end-target < .13f ? end : target;
                    float butt = Mathf.Min(span,begin+pitch+.12f) + (WheatField.Noise(seed,salt+6)-.5f)*.035f;
                    float tip = .117f + WheatField.Noise(seed,salt+3)*.016f;
                    float nick = WheatField.Noise(seed,salt+8)*.026f;
                    Vector3 a = new Vector3(side*begin,.092f,z);
                    Vector3 b = new Vector3(side*begin,.092f,next-.005f);
                    Vector3 c = new Vector3(side*(butt-nick),tip,next-.007f);
                    Vector3 d = new Vector3(side*butt,tip-.006f,z+.003f);
                    Vector3 cFoot = c-Vector3.up*.030f, dFoot = d-Vector3.up*.030f;
                    Color tone = Color.Lerp(weathered,faded,WheatField.Noise(seed,salt+11)*.85f);
                    void Face(Vector3 p,Vector3 q,Vector3 r,Vector3 s,Color color)
                    {
                        if (side > 0) roof.Quad(p,q,r,s,color);
                        else roof.Quad(s,r,q,p,color);
                    }
                    Face(a,b,c,d,tone);
                    Face(d,c,cFoot,dFoot,Color.Lerp(tone,Hex(0x403a32),.34f));
                    Face(a,d,dFoot,a-Vector3.up*.018f,tone);
                    Face(b,b-Vector3.up*.018f,cFoot,c,tone);
                    z = next;
                }
            }
            Paint(ColoredMesh(slope,"Staggered solid roof shakes",roof),Color.white,BuildingFinish.BarnShakes,true);
        }

        private void BarnRidgeCap(Transform barn,Vector3 ridge,float depth,Color color)
        {
            var cap = new MeshDraft();
            var section = new[] {new Vector2(-.205f,.045f),new Vector2(-.191f,.077f),new Vector2(0f,.169f),
                new Vector2(.191f,.077f),new Vector2(.205f,.045f),new Vector2(.192f,.045f),
                new Vector2(.179f,.066f),new Vector2(0f,.151f),new Vector2(-.179f,.066f),new Vector2(-.192f,.045f)};
            for (int i = 0; i < section.Length; i++)
            {
                Vector2 a = section[i], b = section[(i+1)%section.Length];
                Vector3 p = ridge + new Vector3(a.x,a.y,-depth*.5f-.038f);
                Vector3 q = ridge + new Vector3(b.x,b.y,-depth*.5f-.038f);
                Vector3 span = Vector3.forward*(depth+.076f);
                cap.Quad(p,p+span,q+span,q,Color.white);
            }
            Paint(ColoredMesh(barn,"Folded sheet-metal ridge cap",cap),color,BuildingFinish.BarnIron,true);
        }

        private void BarnGatePull(Transform leaf,float x)
        {
            const float y = 1.34f;
            const float z = .123f;
            for (int side = -1; side <= 1; side += 2)
                BuildingBox(leaf,"Latch backplate",new Vector3(x,y+side*.111f,z),
                    new Vector3(.078f,.082f,.026f),BarnIron,BuildingFinish.BarnIron);
            var grip = new MeshDraft();
            grip.Tube(t=>new Vector3(x,y + (t-.5f)*.235f,z+.015f+.086f*Mathf.Sin(t*Mathf.PI)),
                t=>Vector2.one*.016f,Vector3.right,14,9,Hex(0x565149));
            Paint(ColoredMesh(leaf,"Bent iron gate pull",grip),Color.white,BuildingFinish.BarnIron,true);
        }

        private void DressBarnStructure(Transform barn)
        {
            const float west = FarmPlan.BarnLeft, east = FarmPlan.BarnRight, rear = FarmPlan.BarnBack;
            float top = BarnEave-.10f;
            foreach (float z in new[] {-8.66f,-6.50f,-5.17f,-4.46f,-2.55f,-1.27f,1.19f})
            {
                BarnBeam(barn,"West wall framing stud",new Vector3(west+.166f,FarmPlan.BarnFloor,z),
                    new Vector3(west+.166f,top,z),.149f,BarnTimber);
                if (z < -1f)
                    BarnBeam(barn,"East wall framing stud",new Vector3(east-.164f,FarmPlan.BarnFloor,z),
                        new Vector3(east-.164f,top,z),.149f,BarnTimber);
            }
            foreach (float x in new[] {-9.31f,-6.49f,-3.80f,-1.24f,1.54f})
                BarnBeam(barn,"Rear framing stud",new Vector3(x,FarmPlan.BarnFloor,rear+.164f),
                    new Vector3(x,top,rear+.164f),.151f,BarnTimber);
            BarnBeam(barn,"West timber sill rail",new Vector3(west+.15f,.244f,rear+.18f),
                new Vector3(west+.15f,.244f,FarmPlan.BarnFront-.14f),.175f,BarnOldWood);
            BarnBeam(barn,"Rear timber sill rail",new Vector3(west+.19f,.244f,rear+.15f),
                new Vector3(east-.19f,.244f,rear+.15f),.175f,BarnOldWood);

            foreach (float x in new[] {-9.76f,-.58f,2.85f})
            {
                float side = x < -5f ? 1f : -1f;
                Vector3 heel = new Vector3(x,2.42f,LoftEdge-.20f);
                Vector3 shoulder = new Vector3(x+side*.68f,3.04f,LoftEdge-.20f);
                BarnBeam(barn,"Loft post knee brace",heel,shoulder,.148f,BarnOldWood);
                BarnFastener(barn,heel+Vector3.forward*.122f,.021f);
                BarnFastener(barn,Vector3.Lerp(heel,shoulder,.77f)+Vector3.forward*.073f,.019f);
            }
            ShapedBarnTimber(barn,"Sistered timber at the loft rim",new Vector3(-3.85f,2.99f,LoftEdge+.118f),
                new Vector3(3.90f,.232f,.068f),BarnRepairWood,BuildingFinish.BarnWood);
            foreach (float x in new[] {-5.63f,-4.56f,-3.1f,-2.06f})
                Box(barn,"Old square washer",new Vector3(x,2.985f,LoftEdge+.160f),
                    new Vector3(.069f,.069f,.024f),BarnIron);

            float slope = (BarnPeak-BarnEave)/((east-west)*.5f);
            foreach (float x in new[] {-9.5f,-7.77f,-5.64f,-3.75f,-1.86f,.27f,2.0f})
            {
                float y = BarnPeak - Mathf.Abs(x-FarmPlan.BarnMid)*slope - .218f;
                var purlin = ShapedBarnTimber(barn,"Longitudinal roof purlin",new Vector3(x,y,(rear+FarmPlan.BarnFront)*.5f),
                    new Vector3(.143f,.208f,FarmPlan.BarnFront-rear+.61f),BarnOldWood,BuildingFinish.BarnWood);
                purlin.localRotation = Quaternion.Euler(0f,0f,Mathf.Sign(FarmPlan.BarnMid-x)*26f);
            }
            foreach (float z in new[] {-8.67f,-7.40f,-5.92f,-4.38f,-2.92f,-1.36f,.09f,1.58f,2.73f})
                foreach (float x in new[] {west,east})
                    BarnBeam(barn,"Exposed rafter tail",new Vector3(x,4.49f,z),
                        new Vector3(x+Mathf.Sign(x-FarmPlan.BarnMid)*.44f,4.275f,z),.104f,BarnOldWood);

            AddBarnRepairs(barn);
        }

        private void AddBarnRepairs(Transform barn)
        {
            Transform repair = Group(barn,"Family siding repairs",new Vector3(FarmPlan.BarnLeft+.102f,0,-.18f));
            repair.localRotation = Quaternion.Euler(0f,90f,0f);
            foreach (float x in new[] {-.31f,-.035f,.25f})
            {
                float length = .68f + (x+.31f)*.31f;
                ShapedBarnTimber(repair,"Hand-fitted board patch",new Vector3(x,.23f+length*.5f,.024f),
                    new Vector3(.261f,length,.053f),Color.Lerp(BarnRepairWood,BarnInnerBoard,.42f),BuildingFinish.BarnWood);
                foreach (float y in new[] {.35f,.13f+length})
                    Box(repair,"Dark repair nail",new Vector3(x+.071f,y,.054f),new Vector3(.019f,.019f,.012f),BarnIron);
            }
            BarnBeam(repair,"Diagonal cleat over old split",new Vector3(-.57f,.66f,.066f),
                new Vector3(.41f,1.07f,.066f),.075f,BarnBoards);
        }
    }
}
