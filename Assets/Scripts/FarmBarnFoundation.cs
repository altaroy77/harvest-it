using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private void BuildBarnFoundation(Transform barn)
        {
            const float west = FarmPlan.BarnLeft, east = FarmPlan.BarnRight;
            const float back = FarmPlan.BarnBack, front = FarmPlan.BarnFront, mid = FarmPlan.BarnMid;
            const float floor = FarmPlan.BarnFloor, lay = .163f;
            float footing = BuildFoundationMasonry(barn,
                Rect.MinMaxRect(west-lay,back-lay,east+lay,front+lay),floor,false);

            var support = barn.gameObject.AddComponent<BoxCollider>();
            support.center = new Vector3(mid,(floor+footing-.006f)*.5f,(front+back)*.5f);
            support.size = new Vector3(east-west+.05f,floor-footing-.006f,front-back+.02f);
        }

        private void BuildAnnexFoundation(Transform annex,float width,float depth)
        {
            const float lay = .115f;
            BuildFoundationMasonry(annex,Rect.MinMaxRect(-width,-depth-lay,width+lay,depth+lay),HubFloor,true);
        }

        private float BuildFoundationMasonry(Transform parent,Rect outline,float floor,bool annex)
        {
            Transform footing = Group(parent,annex ? "Workshop foundation built against the barn" : "Old fieldstone barn foundation",Vector3.zero);
            var rubble = new MeshDraft();
            var mortar = new MeshDraft();
            var corners = new[] {
                new Vector2(outline.xMin,outline.yMin),new Vector2(outline.xMax,outline.yMin),
                new Vector2(outline.xMax,outline.yMax),new Vector2(outline.xMin,outline.yMax)
            };
            const float bed = .045f, recess = .046f, joint = .009f;
            float cap = floor-bed, bottom = cap-.55f;
            float Ground(float x,float z) => FarmLandscape.BarnYardSurfaceHeight(footing.position.x+x,footing.position.z+z)-footing.position.y;
            for (int i=0;i<corners.Length;i++)
            {
                Vector2 a = corners[i], b = corners[(i+1)%corners.Length];
                int samples = Mathf.CeilToInt(Vector2.Distance(a,b)/.50f);
                for (int sample=0;sample<=samples;sample++)
                {
                    Vector2 probe = Vector2.Lerp(a,b,sample/(float)samples);
                    bottom = Mathf.Min(bottom,Ground(probe.x,probe.y)-.23f);
                }
            }

            int salt = annex ? 3126 : 2171;
            float[] levels = {cap,cap-.124f,cap-.301f,bottom};
            float Level(int index,Vector2 point)
            {
                if (index == 0 || index == levels.Length-1)
                    return levels[index];
                return levels[index]+.020f*Mathf.Sin(3.21f*point.x+4.49f*point.y+index)
                    +.012f*Mathf.Sin(point.x*16.1f-point.y*8.83f+index*3f);
            }
            float Repair(Vector2 point,int course)
            {
                if (annex)
                    return 0f;
                bool entrance = point.y >= FarmPlan.BarnFront-.16f;
                bool rear = point.y <= FarmPlan.BarnBack+.12f;
                if (!entrance && !rear)
                    return 0f;
                float center = entrance ? (course == 0 ? -7.33f : -7.66f) : (course == 0 ? -8.67f : -8.31f);
                return 1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.36f,.91f,Mathf.Abs(point.x-center)));
            }
            Color Weather(Color color,Vector3 point)
            {
                float height = point.y-Ground(point.x,point.z);
                float damp = 1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.008f,.155f,height));
                return Color.Lerp(color,Hex(0x564738),damp*.30f);
            }
            bool JoinsBarn(int index) => annex && (index == 0 || index == 3);
            float CornerRun(int corner,int course,bool alongX)
            {
                if (JoinsBarn(corner))
                    return 0f;
                bool stretcher = ((corner+course)%2 == 0) == alongX;
                return (stretcher ? .480f : .322f)+.095f*WheatField.Noise(corner+course*13,salt+(alongX ? 5 : 17));
            }

            for (int face=0;face<(annex ? 3 : 4);face++)
            {
                Vector2 a = corners[face], b = corners[(face+1)%corners.Length], axis = (b-a).normalized;
                Vector2 inside = new Vector2(-axis.y,axis.x);
                float length = Vector2.Distance(a,b);
                // Inset the ends as well so mortar cannot project through a dressed outer corner.
                float begin = JoinsBarn(face) ? 0f : recess;
                float finish = JoinsBarn((face+1)%corners.Length) ? length : length-recess;
                if (!annex && face == 2)
                {
                    float gap = FarmPlan.BarnGateHalf+.008f;
                    Backing(begin,length*.5f-gap);
                    Backing(length*.5f+gap,finish);
                }
                else
                    Backing(begin,finish);

                void Backing(float from,float to)
                {
                    int count = Mathf.CeilToInt((to-from)/.17f);
                    for (int segment=0;segment<count;segment++)
                    {
                        Vector2 p = a+axis*Mathf.Lerp(from,to,segment/(float)count)+inside*recess;
                        Vector2 q = a+axis*Mathf.Lerp(from,to,(segment+1)/(float)count)+inside*recess;
                        for (int lift=0;lift<levels.Length-1;lift++)
                        {
                            Vector3 bl = new Vector3(p.x,Level(lift+1,p),p.y), br = new Vector3(q.x,Level(lift+1,q),q.y);
                            Vector3 tl = new Vector3(p.x,Level(lift,p),p.y), tr = new Vector3(q.x,Level(lift,q),q.y);
                            mortar.Quad(bl,tl,tr,br,MortarTone(bl,lift+1),MortarTone(tl,lift),MortarTone(tr,lift),MortarTone(br,lift+1));
                        }
                    }
                }

                Color MortarTone(Vector3 point,int lift)
                {
                    float patch = .88f*Repair(new Vector2(point.x,point.z),lift);
                    return Weather(Color.Lerp(Hex(0x817462),Hex(0xad9a7e),patch),point);
                }
            }

            for (int course=0;course<levels.Length-1;course++)
            {
                for (int corner=0;corner<corners.Length;corner++)
                {
                    if (JoinsBarn(corner))
                        continue;
                    Vector2 outer = corners[corner];
                    float sx = corner == 0 || corner == 3 ? 1f : -1f;
                    float sz = corner < 2 ? 1f : -1f;
                    Vector2 inner = outer+new Vector2(sx*CornerRun(corner,course,true),sz*CornerRun(corner,course,false));
                    Rock(outer,inner,course,course*151+corner,true,0f);
                }
                for (int face=0;face<(annex ? 3 : 4);face++)
                {
                    int next = (face+1)%corners.Length;
                    Vector2 a = corners[face], b = corners[next], axis = (b-a).normalized;
                    Vector2 inside = new Vector2(-axis.y,axis.x);
                    float length = Vector2.Distance(a,b);
                    bool across = face%2 == 0;
                    float from = CornerRun(face,course,across), to = length-CornerRun(next,course,across);
                    if (!annex && face == 2)
                    {
                        Run(from,length*.5f-FarmPlan.BarnGateHalf-.008f,face*127);
                        Run(length*.5f+FarmPlan.BarnGateHalf+.008f,to,face*127+51);
                    }
                    else
                        Run(from,to,face*127);

                    void Run(float start,float end,int key)
                    {
                        int count = Mathf.CeilToInt((end-start)/.47f);
                        float seam = start;
                        for (int i=0;i<count;i++)
                        {
                            int seed = course*613+key+i;
                            float cut = i == count-1 ? end : Mathf.Lerp(start,end,(i+1)/(float)count)
                                +(WheatField.Noise(seed,salt+51)-.5f)*.173f;
                            Vector2 first = a+axis*(seam+joint);
                            Vector2 last = a+axis*(cut-joint)+inside*.304f;
                            float patch = Repair(a+axis*((cut+seam)*.5f),course);
                            Rock(first,last,course,seed+57,false,patch);
                            seam = cut;
                        }
                    }
                }
            }

            Paint(ColoredMesh(footing,"Hand-fitted stonework and dressed corner blocks",rubble),Color.white,BuildingFinish.FoundationStone,true);
            Paint(ColoredMesh(footing,"Recessed lime mortar and later repointing",mortar),Color.white,BuildingFinish.FoundationMortar,true);
            BuildFoundationSills(footing,corners,cap,floor,annex);
            return bottom;

            void Rock(Vector2 a,Vector2 b,int course,int seed,bool corner,float repair)
            {
                Vector2 min = Vector2.Min(a,b), max = Vector2.Max(a,b);
                Vector2 center = (a+b)*.5f, span = max-min;
                float low = Level(course+1,center)+.003f, high = Level(course,center)-.004f;
                Color aged = Color.Lerp(Hex(0x766c60),Hex(0xa49680),WheatField.Noise(seed,salt+8));
                aged = Color.Lerp(aged,Hex(0x88867b),.36f*WheatField.Noise(seed,salt+11));
                if (corner)
                    aged = Color.Lerp(aged,Hex(0x95836c),.25f);
                if (annex)
                    aged = Color.Lerp(aged,Hex(0x807d72),.26f);
                Color rock = Color.Lerp(aged,Hex(0xafa08b),repair*(.30f+WheatField.Noise(seed,salt+31)*.30f));
                AddFieldstone(rubble,center,span,low,high,rock,seed+salt,Weather);
            }
        }

        private void BuildFoundationSills(Transform footing,Vector2[] corners,float cap,float floor,bool annex)
        {
            for (int face=0;face<(annex ? 3 : 4);face++)
            {
                Vector2 a = corners[face], b = corners[(face+1)%corners.Length];
                Vector2 axis = (b-a).normalized, inside = new Vector2(-axis.y,axis.x);
                float length = Vector2.Distance(a,b);
                float setback = face%2 == 0 ? .036f : .237f;
                Vector2 start = a+axis*setback, end = b-axis*setback;
                if (!annex && face == 2)
                {
                    float free = FarmPlan.BarnGateHalf+.012f;
                    Sill(start,a+axis*(length*.5f-free));
                    Sill(a+axis*(length*.5f+free),end);
                }
                else
                    Sill(start,end);

                void Sill(Vector2 from,Vector2 to)
                {
                    Vector2 mid = (from+to)*.5f+inside*.137f;
                    float span = Vector2.Distance(from,to);
                    ShapedBarnTimber(footing,"Weathered timber sill between siding and foundation",
                        new Vector3(mid.x,(cap+floor)*.5f+.002f,mid.y),
                        new Vector3(face%2 == 0 ? span : .203f,floor-cap+.012f,face%2 == 0 ? .203f : span),
                        BarnOldWood,BuildingFinish.BarnWood,edgeWear:.25f);
                }
            }
        }

        private static void AddFieldstone(MeshDraft draft,Vector2 center,Vector2 span,float low,float high,
            Color tint,int seed,System.Func<Color,Vector3,Color> weather,float edgeBreak = 1f)
        {
            float Noise(int index) => WheatField.Noise(index,seed);
            const int sides = 8;
            var outline = new[] {new Vector2(-1,-1),new Vector2(1,-1),new Vector2(1,1),new Vector2(-1,1)};
            var ring = new Vector3[4,sides];
            var tones = new Color[4,sides];
            Vector2 half = span*.5f;
            float height = high-low;
            for (int row=0;row<ring.GetLength(0);row++)
            {
                bool rim = row == 0 || row == 3;
                float y = row == 0 ? low : row == 3 ? high
                    : row == 1 ? low+height*.19f : high-height*.17f;
                Vector2 bevel = Vector2.one*(rim ? (.011f+.017f*Noise(row+51))*edgeBreak : .001f);
                for (int octant=0;octant<sides;octant++)
                {
                    int corner = octant/2;
                    Vector2 direction = outline[corner], adjacent = outline[(corner+(octant%2 == 0 ? 3 : 1))%4];
                    float clip = Mathf.Min(.028f+.057f*Noise(octant+41),Mathf.Min(span.x,span.y)*.27f)*edgeBreak;
                    Vector2 point = center+Vector2.Scale(direction,half-bevel)+(adjacent-direction)*(.5f*clip);
                    point += new Vector2(Noise(corner*2+71)-.5f,Noise(corner*2+72)-.5f)*(rim ? .022f : .018f);
                    float split = (Noise(corner+row*8+91)-.5f)*(row == 3 ? .008f : .023f);
                    var vertex = new Vector3(point.x,y+split,point.y);
                    ring[row,octant] = vertex;
                    tones[row,octant] = weather(tint*(.94f+.11f*Noise(101+row*sides+octant)),vertex);
                }
            }
            for (int i=0;i<sides;i++)
            {
                int j = (i+1)%sides;
                for (int row=0;row<3;row++)
                    draft.Quad(ring[row,i],ring[row+1,i],ring[row+1,j],ring[row,j],
                        tones[row,i],tones[row+1,i],tones[row+1,j],tones[row,j]);
                draft.Triangle(new Vector3(center.x,low,center.y),ring[0,i],ring[0,j],tint,tones[0,i],tones[0,j]);
                draft.Triangle(new Vector3(center.x,high,center.y),ring[3,j],ring[3,i],tint,tones[3,j],tones[3,i]);
            }
        }
    }
}
