using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private static readonly Color BarnInnerBoard = Hex(0xa18562);
        private static readonly Color BarnOldWood = Hex(0x6f5842);
        private static readonly Color BarnRepairWood = Hex(0xb1946e);

        private Transform ShapedBarnTimber(Transform parent, string name, Vector3 at, Vector3 size,
            Color tint, BuildingFinish finish, bool solid = false, float edgeWear = 1f, float footTaper = 1f,
            Vector2 endSlopes = default)
        {
            // Work in metres so the worn edges stay the same size on a long beam and a short cleat.
            int axis = size.x > size.y && size.x > size.z ? 0 : size.y > size.z ? 1 : 2;
            float halfLength = size[axis] * .5f;
            float halfA = size[(axis + 1) % 3] * .5f;
            float halfB = size[(axis + 2) % 3] * .5f;
            float chamfer = Mathf.Max(HardEdge,Mathf.Min(.016f, Mathf.Min(halfA, halfB) * .35f) * edgeWear);
            float endEase = Mathf.Min(HardEdge,halfLength*.04f);
            int seed = Mathf.RoundToInt((at.x * 17.37f + at.y * 41.19f + at.z * 68.21f) * 157f);
            var profile = new Vector2[8];
            var draft = new MeshDraft();
            float[] sections = { 0f, .022f, .18f, .34f, .59f, .81f, .97f, 1f };
            Vector3[,] rim = new Vector3[sections.Length, profile.Length];
            Vector3 Point(float length, float a, float b, float endSlope = 0f)
            {
                Vector3 p = Vector3.zero;
                p[axis] = (length + b*endSlope) / size[axis];
                p[(axis+1)%3] = a / size[(axis+1)%3];
                p[(axis+2)%3] = b / size[(axis+2)%3];
                return p;
            }
            for (int section = 0; section < sections.Length; section++)
            {
                float t = sections[section];
                float cupping = Mathf.Sin(t * Mathf.PI);
                float taper = Mathf.Lerp(footTaper,1f,Mathf.InverseLerp(0f,.75f,t));
                float a = halfA*taper - (WheatField.Noise(section,seed+21) * .49f + .11f) * chamfer;
                float b = halfB*taper - (WheatField.Noise(section,seed+37) * .49f + .11f) * chamfer;
                float span = Mathf.Clamp(Mathf.Lerp(-halfLength,halfLength,t),-halfLength+endEase,halfLength-endEase);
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
                float endSlope = Mathf.Lerp(endSlopes.x,endSlopes.y,t);
                for (int i = 0; i < profile.Length; i++)
                    rim[section,i] = Point(span,profile[i].x+bowA,profile[i].y+bowB,endSlope);
            }
            int last = sections.Length-1;
            Vector2 EndProfile(int section,int i)
            {
                int a = (axis+1)%3, b = (axis+2)%3;
                return new Vector2(rim[section,i][a]*size[a],rim[section,i][b]*size[b]);
            }
            Vector3 EndCorner(int section,int i,float end)
            {
                int previous = (i+profile.Length-1)%profile.Length, next = (i+1)%profile.Length;
                Vector2 inset = InsetCorner(EndProfile(section,previous),EndProfile(section,i),EndProfile(section,next),endEase);
                return Point(end,inset.x,inset.y,section == 0 ? endSlopes.x : endSlopes.y);
            }
            for (int i = 0; i < profile.Length; i++)
            {
                int next = (i+1) % profile.Length;
                for (int section = 0; section < last; section++)
                    draft.Quad(rim[section,i],rim[section,next],rim[section+1,next],rim[section+1,i],Color.white);
                Vector3 low = EndCorner(0,i,-halfLength), lowNext = EndCorner(0,next,-halfLength);
                Vector3 high = EndCorner(last,i,halfLength), highNext = EndCorner(last,next,halfLength);
                draft.Quad(low,lowNext,rim[0,next],rim[0,i],Color.white);
                draft.Quad(rim[last,i],rim[last,next],highNext,high,Color.white);
                draft.Triangle(Point(-halfLength,0,0),lowNext,low,Color.white);
                draft.Triangle(Point(halfLength,0,0),high,highNext,Color.white);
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

        private Transform BarnGateHanger(Transform leaf,float x)
        {
            const float axleY = GateRailY+GateRailHeight*.5f+BarnGateLeaf.RollerRadius-GateLeafBase;
            BuildingBox(leaf,"Forged roller strap",new Vector3(x,axleY-.141f,.226f),
                new Vector3(.090f,.343f,.030f),BarnIron,BuildingFinish.BarnIron);
            BuildingBox(leaf,"Bent strap foot seated on the wooden stile",new Vector3(x,axleY-.271f,.176f),
                new Vector3(.097f,.084f,.126f),BarnIron,BuildingFinish.BarnIron);
            foreach (float y in new[] {axleY+.001f,axleY-.272f})
                BarnFastener(leaf,new Vector3(x,y,.242f),.018f);

            var iron = new MeshDraft();
            iron.TurnedProfile(new[] {
                new Vector2(-.030f,.018f),new Vector2(-.030f,.081f),new Vector2(-.026f,.087f),
                new Vector2(-.022f,.087f),new Vector2(-.018f,.073f),new Vector2(.018f,.073f),
                new Vector2(.022f,.087f),new Vector2(.026f,.087f),new Vector2(.030f,.081f),
                new Vector2(.030f,.018f)
            },Vector3.forward,32,Hex(0x56514a));
            Transform wheel = ColoredMesh(leaf,"Grooved cast-iron gate roller",iron);
            wheel.localPosition = new Vector3(x,axleY,GateRollerDepth);
            Paint(wheel,Color.white,BuildingFinish.BarnIron,true);
            for (int i=0;i<3;i++)
            {
                float angle = 120f*i;
                Vector3 radial = Quaternion.Euler(0,0,angle)*Vector3.up;
                Transform rib = BuildingBox(wheel,"Raised rib in the roller casting",radial*.051f+Vector3.forward*.032f,
                    new Vector3(.014f,.043f,.009f),BarnIron,BuildingFinish.BarnIron);
                rib.localRotation = Quaternion.Euler(0,0,angle);
            }
            return wheel;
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
                    Vector3 cTop = c-Vector3.right*(side*HardEdge), dTop = d-Vector3.right*(side*HardEdge);
                    Vector3 cEdge = c-Vector3.up*HardEdge, dEdge = d-Vector3.up*HardEdge;
                    Vector3 cFoot = c-Vector3.up*.030f, dFoot = d-Vector3.up*.030f;
                    Color tone = Color.Lerp(weathered,faded,WheatField.Noise(seed,salt+11)*.85f);
                    void Face(Vector3 p,Vector3 q,Vector3 r,Vector3 s,Color color)
                    {
                        if (side > 0) roof.Quad(p,q,r,s,color);
                        else roof.Quad(s,r,q,p,color);
                    }
                    void Corner(Vector3 p,Vector3 q,Vector3 r)
                    {
                        if (side > 0) roof.Triangle(p,q,r,tone);
                        else roof.Triangle(p,r,q,tone);
                    }
                    Face(a,b,cTop,dTop,tone);
                    Face(dTop,cTop,cEdge,dEdge,tone);
                    Face(dEdge,cEdge,cFoot,dFoot,Color.Lerp(tone,Hex(0x403a32),.34f));
                    Face(a,dTop,dEdge,dFoot,tone);
                    Corner(a,dFoot,a-Vector3.up*.018f);
                    Face(b,b-Vector3.up*.018f,cFoot,cEdge,tone);
                    Corner(b,cEdge,cTop);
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

        private void DressBarnStructure(Transform barn)
        {
            const float west = FarmPlan.BarnLeft, east = FarmPlan.BarnRight;
            BuildBarnWallFrame(barn);
            BuildBarnRoofFrame(barn);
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
