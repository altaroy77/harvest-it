using System.Collections.Generic;
using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private const float BarnGateLeafHeight = 3.13f;
        private const float GateTrimBack = .073f, GateTrimFace = .146f;
        private const float GateLeafBase = FarmPlan.BarnFloor+.044f, GateLeafPlane = .275f;
        private const float GateRailY = BarnGateHeight+.043f, GateRailHeight = .056f;
        private const float GateRollerDepth = .18f, GateHandleHeight = 1.16f;
        private readonly BarnGateLeaf[] barnGates = new BarnGateLeaf[2];

        private void TickBarnGates(FarmState state,float delta)
        {
            BarnGateLeaf left = barnGates[0], right = barnGates[1];
            if (!left.Moving && !right.Moving)
                return;
            Physics.SyncTransforms();
            left.Step(delta);
            right.Step(delta);
            Physics.SyncTransforms();
            state.leftBarnGateClosure = left.Closure;
            state.rightBarnGateClosure = right.Closure;
        }

        private void BuildBarnGateRail(Transform barn)
        {
            const float mid = FarmPlan.BarnMid, front = FarmPlan.BarnFront, length = 9.17f;
            const float railZ = GateLeafPlane+GateRollerDepth, railDepth = .032f;
            BuildingBox(barn,"Continuous flat iron barn door rail",
                new Vector3(mid,GateRailY,front+railZ),new Vector3(length,GateRailHeight,railDepth),
                BarnIron,BuildingFinish.BarnIron);
            for (int i=-4;i<=4;i++)
            {
                float x = mid+i*1.065f;
                BuildingBox(barn,"Forged stand-off supporting the gate rail",new Vector3(x,GateRailY,front+.270f),
                    new Vector3(.048f,.045f,.340f),BarnIron,BuildingFinish.BarnIron);
                BuildingBox(barn,"Rail stand-off mounting foot",new Vector3(x,GateRailY,front+.095f),
                    new Vector3(.096f,.121f,.035f),BarnIron,BuildingFinish.BarnIron);
            }
            foreach (float side in new[] {-1f,1f})
                BuildingBox(barn,"Bolted gate rail stop",new Vector3(mid+side*4.53f,GateRailY+.038f,front+railZ),
                    new Vector3(.053f,.143f,.084f),BarnIron,BuildingFinish.BarnIron);
        }

        private void BarnGateFrame(Transform leaf, float width, int side,BarnGateLeaf door)
        {
            const float edge = .013f, stileWidth = .167f, railHeight = .142f;
            float face = (GateTrimBack+GateTrimFace)*.5f;
            float depth = GateTrimFace-GateTrimBack;
            float stile = width*.5f-edge-stileWidth*.5f;
            float inside = stile-stileWidth*.5f;
            const float bottom = .089f, middle = 1.57f, top = BarnGateLeafHeight-.089f;
            foreach (float x in new[] {-stile,stile})
            {
                ShapedBarnTimber(leaf,"Continuous gate stile",new Vector3(x,BarnGateLeafHeight*.5f,face),
                    new Vector3(stileWidth,BarnGateLeafHeight-2f*edge,depth),BarnTrim,BuildingFinish.BarnPaint,edgeWear:.38f);
                door.AddRoller(BarnGateHanger(leaf,x));
                foreach (float y in new[] {bottom,middle})
                    BarnFastener(leaf,new Vector3(x-Mathf.Sign(x)*.025f,y,GateTrimFace),.011f);
            }
            foreach (float y in new[] {bottom,middle,top})
                ShapedBarnTimber(leaf,"Gate rail seated between the stiles",new Vector3(0,y,face),
                    new Vector3(inside*2f-.003f,railHeight,depth),BarnTrim,BuildingFinish.BarnPaint,edgeWear:.32f);
            float railHalf = railHeight*.5f+.001f;
            BarnGateCrossbrace(leaf,inside-.001f,bottom+railHalf,middle-railHalf);
            BarnGateCrossbrace(leaf,inside-.001f,middle+railHalf,top-railHalf);
            BarnGatePull(leaf,-side*stile,door,false);
            BarnGatePull(leaf,-side*stile,door,true);
        }

        private void BarnGateCrossbrace(Transform leaf,float inside,float bottom,float top)
        {
            const float halfWidth = .059f;
            var bay = new List<Vector2> {new Vector2(-inside,bottom),new Vector2(inside,bottom),
                new Vector2(inside,top),new Vector2(-inside,top)};
            Vector2 center = new Vector2(0,(bottom+top)*.5f);
            Vector2 rise = new Vector2(inside*2f,top-bottom);
            Vector2 runA = rise.normalized, runB = new Vector2(-runA.x,runA.y);
            Vector2 normalA = new Vector2(runA.y,-runA.x), normalB = new Vector2(runB.y,-runB.x);
            List<Vector2> Strip(Vector2 normal) => CutGateProfile(
                CutGateProfile(bay,center,normal,halfWidth),center,-normal,halfWidth);
            AddGateBrace(leaf,"Front diagonal fitted to the gate frame",Strip(normalA),center,runA,normalB,rise.magnitude,true);
            AddGateBrace(leaf,"Rear diagonal let into the front brace",Strip(normalB),center,runB,normalA,rise.magnitude,false);
            BarnFastener(leaf,new Vector3(0,center.y,GateTrimFace+.001f),.013f);
            foreach (Vector2 run in new[] {runA,runB})
                foreach (float sign in new[] {-1f,1f})
                {
                    Vector2 pin = center+run*sign*(rise.magnitude*.5f-.112f);
                    BarnFastener(leaf,new Vector3(pin.x,pin.y,GateTrimFace+.001f),.0105f);
                }

            void AddGateBrace(Transform owner,string name,List<Vector2> strip,Vector2 origin,Vector2 run,
                Vector2 crossing,float length,bool outer)
            {
                // Each timber keeps one full layer and loses half its depth at the crossing.
                const float lap = (GateTrimBack+GateTrimFace)*.5f;
                var draft = new MeshDraft();
                float depth = GateTrimFace-GateTrimBack;
                Vector2 across = new Vector2(run.y,-run.x);
                Vector3 Point(Vector2 point,float z)
                {
                    Vector2 offset = point-origin;
                    return new Vector3(Vector2.Dot(offset,across)/(2f*halfWidth),Vector2.Dot(offset,run)/length,(z-lap)/depth);
                }
                void Extrude(List<Vector2> points,float back,float front,bool easeBack,bool easeFront)
                {
                    Vector2 middle = Vector2.zero;
                    var shoulder = new Vector2[points.Count*2];
                    var inset = new Vector2[points.Count];
                    for (int i = 0; i < points.Count; i++)
                    {
                        Vector2 p = points[i];
                        middle += p;
                        Vector2 previous = points[(i+points.Count-1)%points.Count], next = points[(i+1)%points.Count];
                        Vector2 incoming = (p-previous).normalized, outgoing = (next-p).normalized;
                        inset[i] = InsetCorner(previous,p,next,HardEdge);
                        shoulder[2*i] = inset[i]+new Vector2(incoming.y,-incoming.x)*HardEdge;
                        shoulder[2*i+1] = inset[i]+new Vector2(outgoing.y,-outgoing.x)*HardEdge;
                    }
                    middle /= points.Count;
                    float nearBack = back+(easeBack ? HardEdge : 0f);
                    float nearFront = front-(easeFront ? HardEdge : 0f);
                    for (int i = 0; i < shoulder.Length; i++)
                    {
                        int j = (i+1)%shoulder.Length;
                        bool corner = i/2 == j/2;
                        Vector2 a = shoulder[i], b = shoulder[j];
                        Vector3 lowA = Point(a,nearBack), lowB = Point(b,nearBack);
                        Vector3 highA = Point(a,nearFront), highB = Point(b,nearFront);
                        draft.Quad(lowA,lowB,highB,highA,Color.white);

                        Vector3 frontA = Point(easeFront ? inset[i/2] : a,front);
                        Vector3 frontB = Point(easeFront ? inset[j/2] : b,front);
                        if (easeFront && corner)
                            draft.Triangle(highA,highB,frontA,Color.white);
                        else
                        {
                            if (easeFront) draft.Quad(highA,highB,frontB,frontA,Color.white);
                            draft.Triangle(Point(middle,front),frontA,frontB,Color.white);
                        }

                        Vector3 backA = Point(easeBack ? inset[i/2] : a,back);
                        Vector3 backB = Point(easeBack ? inset[j/2] : b,back);
                        if (easeBack && corner)
                            draft.Triangle(backA,lowB,lowA,Color.white);
                        else
                        {
                            if (easeBack) draft.Quad(backA,backB,lowB,lowA,Color.white);
                            draft.Triangle(Point(middle,back),backB,backA,Color.white);
                        }
                    }
                }
                Extrude(strip,outer ? lap : GateTrimBack,outer ? GateTrimFace : lap,!outer,outer);
                foreach (float direction in new[] {-1f,1f})
                {
                    var end = CutGateProfile(strip,origin,crossing*direction,-halfWidth-.0015f);
                    Extrude(end,outer ? GateTrimBack : lap,outer ? lap : GateTrimFace,outer,!outer);
                }
                Transform timber = ColoredMesh(owner,name,draft);
                timber.localPosition = new Vector3(origin.x,origin.y,lap);
                timber.localRotation = Quaternion.FromToRotation(Vector3.up,new Vector3(run.x,run.y,0));
                timber.localScale = new Vector3(2f*halfWidth,length,depth);
                Paint(timber,BarnTrim,BuildingFinish.BarnPaint,quietWoodGrain:true);
            }
        }

        private static List<Vector2> CutGateProfile(List<Vector2> outline,Vector2 origin,Vector2 normal,float offset)
        {
            var result = new List<Vector2>();
            Vector2 previous = outline[outline.Count-1];
            float previousDistance = Vector2.Dot(previous-origin,normal)-offset;
            foreach (Vector2 current in outline)
            {
                float distance = Vector2.Dot(current-origin,normal)-offset;
                if ((distance <= 0f) != (previousDistance <= 0f))
                    result.Add(Vector2.Lerp(previous,current,previousDistance/(previousDistance-distance)));
                if (distance <= 0f) result.Add(current);
                previous = current;
                previousDistance = distance;
            }
            return result;
        }

        private void BarnGatePull(Transform leaf,float x,BarnGateLeaf door,bool inside)
        {
            const float halfGrip = .118f;
            float standOff = inside ? .029f : .075f;
            Transform pull = Group(leaf,inside ? "Shallow interior gate pull" : "Forged pull on the leading stile",
                new Vector3(x,GateHandleHeight,inside ? -.080f : GateTrimFace));
            if (inside)
                pull.localRotation = Quaternion.Euler(0,180f,0);
            for (int side = -1; side <= 1; side += 2)
            {
                Transform foot = Primitive(PrimitiveType.Cylinder,pull,"Oval mounting foot",
                    new Vector3(0,side*(halfGrip+.012f),.008f),new Vector3(.063f,.011f,.090f),BarnIron).transform;
                foot.localRotation = Quaternion.Euler(90f,0f,0f);
                Paint(foot,BarnIron,BuildingFinish.BarnIron);
                BarnFastener(pull,new Vector3(0,side*(halfGrip+.037f),.019f),.009f);
            }
            var grip = new MeshDraft();
            float Arch(float t) => Mathf.Max(0f,Mathf.Sin(Mathf.PI*t));
            grip.Tube(t=>new Vector3(0,Mathf.Lerp(-halfGrip,halfGrip,t),.015f+standOff*Mathf.Pow(Arch(t),.69f)),
                t=>new Vector2(.011f,.010f)+Vector2.one*(.004f*Arch(t)),Vector3.right,24,10,Hex(0x514b42));
            Paint(ColoredMesh(pull,"Tapered hand-forged grip",grip),Color.white,BuildingFinish.BarnIron,true);
            Action(pull,"Use the sliding gate pull",new Vector3(0,0,.043f+standOff*.5f),
                new Vector3(.18f,.405f,.105f),FarmAction.BarnGate).Gate = door;
        }
    }
}
