using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmWheelbarrow
    {
        internal const int Piles = 6;
        internal const int Capacity = Piles * FarmState.CellsPerSite;
        private const float HandleReach = 1.34f, WheelRadius = .24f, DumpSeconds = .72f;
        private static readonly Vector3 AxleOffset = new Vector3(0,WheelRadius,.67f);
        private static readonly Vector3 RaisedLip = AxleOffset + Quaternion.Euler(62f,0f,0f)*
            (new Vector3(0,.568f,.547f)-AxleOffset);
        private static readonly Vector3 HullCenter = new Vector3(0,.40f,-.04f);
        private static readonly Vector3 HullHalfSize = new Vector3(.40f,.25f,.91f);
        private readonly Transform liftPivot, wheel;
        private readonly BoxCollider hull;
        private readonly Transform[] cargo = new Transform[Piles];
        private readonly Collider[] overlaps = new Collider[16];
        private readonly RaycastHit[] surfaces = new RaycastHit[12], moves = new RaycastHit[16];
        private float roll, lift, dump;
        private int displayedUnits = -1;

        internal Transform Body { get; }
        internal bool Pushing { get; private set; }
        internal bool Tipping => dump > 0;
        internal Vector3 HandleStand => Body.position-Quaternion.Euler(0,Body.eulerAngles.y,0)*Vector3.forward*HandleReach;
        internal bool AtIntake
        {
            get
            {
                Vector3 chute = FarmPlan.WheelbarrowIntake;
                Vector3 lip = Body.TransformPoint(RaisedLip)-chute;
                Vector3 front = Quaternion.Euler(0,Body.eulerAngles.y,0)*Vector3.forward;
                return Mathf.Abs(lip.x)<.49f && lip.z>=.04f && lip.z<=.61f
                    && Vector3.Dot(front,Vector3.back)>.68f
                    && Mathf.Abs(Body.position.y-FarmLandscape.Height(chute.x,chute.z))<.37f;
            }
        }

        internal FarmWheelbarrow(FarmWorld world, Transform parent, BoxPose saved, int units)
        {
            Body=Group(parent,"One-wheel garden barrow",Vector3.zero);
            if (saved.saved)
                Body.SetPositionAndRotation(saved.position,saved.rotation);
            else
                Body.SetPositionAndRotation(FarmLandscape.OnGround(FarmPlan.WheelbarrowBay,.015f),
                    Quaternion.Euler(0,21f,0));

            liftPivot=Group(Body,"Lift around the wheel axle",AxleOffset);
            Transform frame=Group(liftPivot,"Barrow frame",-AxleOffset);
            wheel=Group(Body,"Rolling barrow wheel",AxleOffset);
            Build(world,frame,wheel);
            hull=Body.gameObject.AddComponent<BoxCollider>();
            hull.center=new Vector3(0,.34f,-.025f);
            hull.size=new Vector3(.81f,.66f,1.90f);
            Body.gameObject.AddComponent<FarmUse>().Action=FarmAction.Wheelbarrow;
            for (int i=0;i<cargo.Length;i++)
            {
                Transform bundle=world.Bundle(frame,"Loose wheat in the barrow");
                bundle.localPosition=CargoPlace(i);
                bundle.localRotation=Quaternion.Euler(89f,-7f+(i%3)*7f,3f);
                cargo[i]=bundle;
            }
            SetCargo(units);
        }

        internal static bool NearHandles(Vector3 feet,Vector3 stand) =>
            (new Vector2(feet.x-stand.x,feet.z-stand.z)).sqrMagnitude<.96f*.96f
            && Mathf.Abs(feet.y-stand.y)<.64f;

        internal bool CanPushFrom(Vector3 feet,float yaw,CharacterController player)
        {
            var pose=PushPose(feet,yaw);
            return FarmPlan.Playable(pose.position) && Mathf.Abs(pose.position.y-feet.y)<.62f
                && Clear(pose,player);
        }

        internal float Turn(Vector3 feet,float yaw,float change,CharacterController player)
        {
            int steps=Mathf.CeilToInt(Mathf.Abs(change)/7f);
            float accepted=yaw;
            for (int step=1;step<=steps;step++)
            {
                float next=yaw+change*step/steps;
                if (!CanPushFrom(feet,next,player))
                    break;
                accepted=next;
            }
            return accepted;
        }

        internal bool CanMove(Vector3 feet, Vector3 movement, float yaw, CharacterController player)
        {
            if (!CanPushFrom(feet+movement,yaw,player))
                return false;
            float distance=movement.magnitude;
            if (distance<.0001f)
                return true;
            var pose=PushPose(feet,yaw);
            int count=Physics.BoxCastNonAlloc(pose.position+pose.rotation*HullCenter,HullHalfSize,movement/distance,
                moves,pose.rotation,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for (int i=0;i<count;i++)
                if (moves[i].collider!=player && moves[i].collider!=hull)
                    return false;
            return count<moves.Length;
        }

        internal void BeginPush(Vector3 feet,float yaw)
        {
            Pushing=true;
            hull.enabled=false;
            Follow(feet,yaw,0f);
        }

        internal void Follow(Vector3 feet,float yaw,float travel)
        {
            var pose=PushPose(feet,yaw);
            Body.SetPositionAndRotation(pose.position,pose.rotation);
            roll=Mathf.Repeat(roll+travel/WheelRadius*Mathf.Rad2Deg,360f);
            wheel.localRotation=Quaternion.Euler(roll,0f,0f);
        }

        internal void Park()
        {
            Pushing=false;
            hull.enabled=true;
        }

        internal void Tip() => dump=DumpSeconds;

        internal void Tick(float delta,int units)
        {
            dump=Mathf.Max(0f,dump-delta);
            if (Tipping)
            {
                float phase=1f-dump/DumpSeconds;
                lift=11f+51f*Mathf.Sin(phase*Mathf.PI);
                if (phase>=.48f)
                    SetCargo(units);
                else
                    MoveCargo(Mathf.SmoothStep(0f,.26f,Mathf.InverseLerp(.21f,.48f,phase)));
            }
            else
            {
                lift=Mathf.MoveTowards(lift,Pushing?11f:0f,delta*75f);
                SetCargo(units);
            }
            liftPivot.localRotation=Quaternion.Euler(lift,0f,0f);
        }

        internal BoxPose ParkedPose() => new BoxPose { saved=true, position=Body.position, rotation=Body.rotation };

        private static Vector3 CargoPlace(int i) =>
            new Vector3(i%2==0?-.104f:.104f,.484f+(i/4)*.091f,-.141f+((i/2)%2)*.20f);

        private void MoveCargo(float offset)
        {
            for (int i=0;i<cargo.Length;i++)
                if (cargo[i].gameObject.activeSelf)
                    cargo[i].localPosition=CargoPlace(i)+Vector3.forward*offset;
        }

        private void SetCargo(int units)
        {
            if (displayedUnits==units)
                return;
            displayedUnits=units;
            for (int i=0;i<cargo.Length;i++)
            {
                float fill=Mathf.Clamp01((units-i*FarmState.CellsPerSite)/(float)FarmState.CellsPerSite);
                cargo[i].gameObject.SetActive(fill>0f);
                if (fill>0f)
                {
                    cargo[i].localPosition=CargoPlace(i);
                    cargo[i].localScale=new Vector3(.63f,.56f,.52f)*Mathf.Lerp(.54f,1f,Mathf.Sqrt(fill));
                }
            }
        }

        private (Vector3 position,Quaternion rotation) PushPose(Vector3 feet,float yaw)
        {
            Vector3 forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            Vector3 center=feet+forward*HandleReach;
            float front=Floor(center+forward*AxleOffset.z,feet.y);
            float rear=Floor(center-forward*.49f,feet.y);
            center.y=Mathf.Lerp(rear,front,.49f/(AxleOffset.z+.49f))+.012f;
            return (center,Quaternion.LookRotation(forward+Vector3.up*((front-rear)/(AxleOffset.z+.49f))));
        }

        private float Floor(Vector3 point,float reference)
        {
            Vector3 from=new Vector3(point.x,reference+.44f,point.z);
            int count=Physics.RaycastNonAlloc(from,Vector3.down,surfaces,1.45f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float best=float.NegativeInfinity;
            for (int i=0;i<count;i++)
            {
                RaycastHit hit=surfaces[i];
                if (hit.collider!=hull && hit.rigidbody==null && hit.normal.y>.65f && hit.point.y<=reference+.28f)
                    best=Mathf.Max(best,hit.point.y);
            }
            return float.IsNegativeInfinity(best) ? FarmLandscape.Height(point.x,point.z) : best;
        }

        private bool Clear((Vector3 position,Quaternion rotation) pose,CharacterController player)
        {
            int count=Physics.OverlapBoxNonAlloc(pose.position+pose.rotation*HullCenter,HullHalfSize,
                overlaps,pose.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for (int i=0;i<count;i++)
                if (overlaps[i]!=hull && overlaps[i]!=player)
                    return false;
            return count<overlaps.Length;
        }

        private static Transform Group(Transform parent,string name,Vector3 point)
        {
            Transform part=new GameObject(name).transform;
            part.SetParent(parent,false);
            part.localPosition=point;
            return part;
        }

        private static void Build(FarmWorld world,Transform frame,Transform wheel)
        {
            Color iron=FarmWorld.Hex(0x47483d), olive=FarmWorld.Hex(0x64745b), lip=FarmWorld.Hex(0x8e9470);
            Color ash=FarmWorld.Hex(0xa8804f), grip=FarmWorld.Hex(0x655044);
            Vector3[] mouth=
            {
                new Vector3(-.338f,.617f,-.475f),new Vector3(-.408f,.648f,-.291f),
                new Vector3(-.378f,.617f,.322f),new Vector3(-.239f,.568f,.547f),
                new Vector3(.239f,.568f,.547f),new Vector3(.378f,.617f,.322f),
                new Vector3(.408f,.648f,-.291f),new Vector3(.338f,.617f,-.475f)
            };
            MeshDraft pan=new MeshDraft(), edge=new MeshDraft();
            Vector3 FloorCorner(Vector3 v) => new Vector3(v.x*.77f,.354f,v.z*.76f-.086f);
            for (int i=0;i<mouth.Length;i++)
            {
                int next=(i+1)%mouth.Length;
                Vector3 a=mouth[i], b=mouth[next], lowerA=FloorCorner(a), lowerB=FloorCorner(b);
                Color paint=Color.Lerp(olive,lip,WheatField.Noise(i,824)*.34f);
                pan.Quad(lowerA,lowerB,b,a,paint);
                pan.Triangle(new Vector3(0,.354f,0),lowerA,lowerB,paint*.86f);
                edge.Tube(t=>Vector3.Lerp(a,b,t),t=>new Vector2(.022f,.019f),Vector3.up,2,9,lip);
                edge.Bicone(Vector3.Lerp(lowerA,a,.49f)+a.normalized*.004f,Vector3.up*.015f,.018f,iron);
            }
            world.ColoredMesh(frame,"Pressed sage-green steel tray",pan);
            world.ColoredMesh(frame,"Rolled rim and tray rivets",edge);

            var ashFrame=new MeshDraft();
            var supports=new MeshDraft();
            foreach (float side in new[] {-1f,1f})
            {
                Vector3 Rail(float t) => new Vector3(side*Mathf.Lerp(.294f,.099f,t),
                    Mathf.Lerp(.61f,.247f,Mathf.SmoothStep(0f,1f,t/.46f)),-1.10f+1.79f*t);
                ashFrame.Tube(Rail,t=>new Vector2(.034f,.036f),Vector3.up,22,10,ash);
                ashFrame.Tube(t=>Rail(t*.125f),t=>Vector2.one*.039f,Vector3.up,10,12,grip);
                Vector3 Leg(float t) => t<.5f ? Vector3.Lerp(new Vector3(side*.177f,.338f,-.10f),
                    new Vector3(side*.27f,.034f,-.351f),2f*t) :
                    Vector3.Lerp(new Vector3(side*.27f,.034f,-.351f),new Vector3(side*.255f,.376f,-.568f),2f*t-1f);
                supports.Tube(Leg,t=>Vector2.one*.025f,Vector3.right,12,8,iron);
                world.Box(frame,"Leg foot pad",new Vector3(side*.27f,.025f,-.352f),new Vector3(.077f,.043f,.132f),iron);
                world.Box(frame,"Stirrup mounting plate",new Vector3(side*.258f,.351f,-.534f),new Vector3(.061f,.081f,.213f),iron);
            }
            world.ColoredMesh(frame,"Curved ash handles and grips",ashFrame);
            world.ColoredMesh(frame,"Folded steel landing legs",supports);
            world.Box(frame,"Cross-brace beneath the tray",new Vector3(0,.316f,-.229f),
                new Vector3(.64f,.051f,.10f),iron);
            Transform axle=world.Primitive(PrimitiveType.Cylinder,frame,"Axle pin",AxleOffset,
                new Vector3(.060f,.131f,.060f),iron).transform;
            axle.localEulerAngles=Vector3.forward*90f;
            FarmWheel.Build(world,wheel,WheelRadius,.132f,1f,17);
            Transform back=world.Primitive(PrimitiveType.Cylinder,wheel,"Far side axle cap",new Vector3(-.073f,0,0),
                new Vector3(.118f,.014f,.118f),iron).transform;
            back.localEulerAngles=Vector3.forward*90f;
        }
    }

    internal sealed partial class FarmWorld
    {
        internal FarmWheelbarrow Wheelbarrow { get; private set; }

        private void SyncWheelbarrow(FarmState state)
        {
            if (!state.Owns(Purchase.Wheelbarrow) || Wheelbarrow!=null)
                return;
            Wheelbarrow=new FarmWheelbarrow(this,root,state.wheelbarrowPose,state.wheelbarrowWheat);
            Transform chute=Group(root,"Low grain chute at the barn",FarmLandscape.OnGround(FarmPlan.WheelbarrowIntake));
            Color wood=Hex(0xa78154), dark=Hex(0x735539), iron=Hex(0x535643);
            for (int i=0;i<5;i++)
                BuildingBox(chute,"Grain chute floor slat",new Vector3((i-2)*.193f,.31f,-.02f),
                    new Vector3(.185f,.081f,.61f),wood,BuildingFinish.Timber);
            foreach (float side in new[] {-.513f,.513f})
            {
                BuildingBox(chute,"Grain chute side rail",new Vector3(side,.455f,-.014f),
                    new Vector3(.072f,.251f,.65f),dark,BuildingFinish.Timber);
                BuildingBox(chute,"Grain chute support",new Vector3(side,.148f,.139f),
                    new Vector3(.098f,.303f,.124f),dark,BuildingFinish.Timber,true);
            }
            BuildingBox(chute,"Back against the barn",new Vector3(0,.61f,-.323f),
                new Vector3(1.05f,.60f,.10f),wood,BuildingFinish.Timber);
            Box(chute,"Steel wear edge",new Vector3(0,.364f,.287f),new Vector3(1.045f,.048f,.041f),iron);
        }
    }
}
