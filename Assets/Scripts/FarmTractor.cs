using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmTractor
    {
        private readonly CharacterController motor;
        private readonly Transform[] hub = new Transform[4], wheel = new Transform[4];
        private readonly Transform mower;
        private const float CutterHalfWidth = 1.19f;
        private FarmTrailer trailer;
        private float speed, heading, vertical, spin, nextCut;
        private bool cutting;

        internal Transform Body { get; }
        internal Transform Driver { get; }
        internal bool Cutting => cutting;
        internal bool CanUnloadTrailer => Mathf.Abs(speed) < 1.15f
            && (new Vector2(Body.position.x-FarmPlan.TrailerPad.x,Body.position.z-FarmPlan.TrailerPad.z)).sqrMagnitude <= 16f;
        internal Vector3 ExitPoint => Body.position - Body.right * 1.45f;

        internal FarmTractor(FarmWorld world, Transform parent, Vector3 bay, FarmState state)
        {
            Body = new GameObject("David's compact tractor").transform;
            Body.SetParent(parent,false);
            Vector3 position = new Vector3(state.tractorX,0,state.tractorZ);
            bool parked = state.tractorParked && FarmPlan.Playable(position);
            bool relocated = false;
            Body.position = parked ? world.ParkedTractorPosition(position,bay,out relocated) : FarmLandscape.OnGround(bay);
            heading = parked && !relocated ? state.tractorYaw : 0f;
            Body.rotation = Quaternion.Euler(0,heading,0);
            motor = Body.gameObject.AddComponent<CharacterController>();
            motor.height = 1.72f;
            motor.center = Vector3.up*.89f;
            motor.radius = .86f;
            motor.stepOffset = .31f;
            motor.slopeLimit = 37f;
            motor.minMoveDistance = 0f;
            Driver = new GameObject("Driver's eye").transform;
            Driver.SetParent(Body,false);
            Driver.localPosition = new Vector3(0,1.77f,-.81f);

            BuildBodywork(world);
            for (int i=0; i<wheel.Length; i++)
            {
                bool rear=i<2;
                float side=i%2==0?-1f:1f;
                float radius=rear?.579f:.36f, width=rear?.33f:.195f;
                hub[i]=new GameObject("Wheel steering joint").transform;
                hub[i].SetParent(Body,false);
                hub[i].localPosition=new Vector3(side*(rear?.825f:.603f),radius,rear?-.765f:.87f);
                wheel[i]=new GameObject("Rolling tractor wheel").transform;
                wheel[i].SetParent(hub[i],false);
                FarmWheel.Build(world,wheel[i],radius,width,side,rear?19:17);
            }

            mower=new GameObject("Front cutting bar").transform;
            mower.SetParent(Body,false);
            mower.localPosition=new Vector3(0,.25f,1.55f);
            BuildMower(world);
            BuildSteeringEquipment(world);
            Transform use = new GameObject("Climb on the tractor").transform;
            use.SetParent(Body,false);
            use.localPosition=new Vector3(0,1f,-.49f);
            BoxCollider trigger=use.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger=true;
            trigger.size=new Vector3(2.06f,1.58f,1.39f);
            use.gameObject.AddComponent<FarmUse>().Action=FarmAction.Tractor;
            SyncEquipment(world,state);
        }

        internal void SyncEquipment(FarmWorld world, FarmState state)
        {
            ShowMowerEquipment(state.progress.Rank(FarmSkill.Mower));
            int steeringRank=state.progress.Rank(FarmSkill.Steering);
            ShowSteeringEquipment(steeringRank);
            motor.slopeLimit = 37f + steeringRank*4f;
            if (state.progress.TrailerCapacity > 0)
            {
                trailer ??= new FarmTrailer(world,Body);
                trailer.ShowCargo(state.progress.trailerWheat,state.progress.TrailerCapacity);
                world.ShowTrailerPad();
            }
        }

        internal void ToggleBar() => cutting = !cutting;

        internal void Stop()
        {
            cutting = false;
            speed = 0f;
        }

        internal int Drive(FarmWorld world, FarmState state, float throttle, float steer, float delta)
        {
            speed = Mathf.MoveTowards(speed, throttle * (throttle >= 0 ? cutting ? 5.2f : 8.7f : 2.7f), delta*4.4f);
            heading += steer * Mathf.Clamp(speed,-2.8f,2.8f) * 18f * delta * state.progress.SteeringResponse;
            Body.rotation = Quaternion.Euler(0,heading,0);
            motor.Move((Body.forward * speed + Vector3.up * vertical) * delta);
            vertical = motor.isGrounded ? -2.35f : Mathf.Max(-16f,vertical-15.5f*delta);
            Vector3 position=Body.position;
            if(!FarmPlan.Playable(position))
            {
                motor.enabled=false;
                Body.position=FarmLandscape.OnGround(new Vector3(Mathf.Clamp(position.x,-476,468),0,Mathf.Clamp(position.z,-222,741)));
                motor.enabled=true;
                speed=0f;
            }
            spin+=speed*delta*101f;
            for(int i=0;i<wheel.Length;i++)
            {
                wheel[i].localRotation=Quaternion.Euler(i<2?spin:spin*1.61f,0,0);
                if(i>=2) hub[i].localRotation=Quaternion.Euler(0,steer*27f,0);
            }
            steeringFace.localRotation=Quaternion.Euler(0,-steer*108f,0);
            mower.localPosition=new Vector3(0,cutting?.21f:.33f,1.55f);
            trailer?.Follow(Body,speed,delta);
            nextCut-=delta;
            if(!cutting || speed<.35f || nextCut>0f)
                return 0;
            nextCut=.12f;
            var stroke = new HarvestStroke(mower.position,Body.forward,false,CutterHalfWidth*state.progress.MowerWidth);
            int cut = world.Cut(stroke,state.progress.CanFillTrailer);
            if (cut > 0)
            {
                state.progress.Mark(FarmMilestone.CutByTractor);
                trailer?.ShowCargo(state.progress.trailerWheat,state.progress.TrailerCapacity);
            }
            return cut;
        }

        internal void SavePosition(FarmState state)
        {
            if(state.machine!=MachineStage.Owned)
                return;
            state.tractorParked=true;
            state.tractorX=Body.position.x;
            state.tractorZ=Body.position.z;
            state.tractorYaw=Mathf.Repeat(heading,360f);
        }
    }
}
