using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmTractor
    {
        private readonly CharacterController motor;
        private readonly Transform[] hub = new Transform[4], wheel = new Transform[4];
        private readonly Transform mower;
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
            Body.position = FarmLandscape.OnGround(parked ? position : bay);
            heading = parked ? state.tractorYaw : 0f;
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

            Color paint = FarmWorld.Hex(0x9d503b), accent = FarmWorld.Hex(0xae6650);
            Color steel = FarmWorld.Hex(0x404c49), iron = FarmWorld.Hex(0x51534c), rubber = FarmWorld.Hex(0x333733);
            Color rim = FarmWorld.Hex(0xc5ac78), light = FarmWorld.Hex(0xe5d29a);
            Transform Box(string name, Vector3 at, Vector3 size, Color tint) => world.Box(Body,name,at,size,tint);
            Box("Tractor frame",new Vector3(0,.64f,0),new Vector3(.70f,.27f,2.38f),steel);
            Box("Engine hood",new Vector3(0,1.15f,.60f),new Vector3(.72f,.45f,1.39f),paint);
            Box("Rounded bonnet crown",new Vector3(0,1.401f,.58f),new Vector3(.64f,.095f,1.28f),accent);
            Box("Radiator surround",new Vector3(0,1.12f,1.315f),new Vector3(.72f,.49f,.107f),paint);
            Box("Radiator face",new Vector3(0,1.12f,1.376f),new Vector3(.53f,.38f,.026f),iron);
            for(int i=0;i<8;i++)
                Box("Radiator slot",new Vector3(-.223f+i*.064f,1.119f,1.392f),new Vector3(.025f,.333f,.021f),rubber);
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1f:1f;
                Box("Running board",new Vector3(side*.53f,.63f,-.48f),new Vector3(.37f,.067f,.59f),iron);
                Transform headlamp=world.Primitive(PrimitiveType.Cylinder,Body,"Headlamp bracket",
                    new Vector3(side*.413f,1.24f,1.045f),new Vector3(.20f,.066f,.20f),steel).transform;
                headlamp.localRotation=Quaternion.Euler(90f,0,0);
                Transform lens=world.Primitive(PrimitiveType.Cylinder,headlamp,"Headlamp glass",new Vector3(0,.91f,0),
                    new Vector3(.79f,.092f,.79f),light).transform;
                lens.localRotation=Quaternion.identity;
                for(int j=0;j<7;j++)
                {
                    float angle=(-68f+j*23f)*Mathf.Deg2Rad;
                    Transform fender=Box("Pressed fender",new Vector3(side*.793f,.67f+Mathf.Cos(angle)*.69f,
                        -.77f+Mathf.Sin(angle)*.69f),new Vector3(.382f,.074f,.30f),paint);
                    fender.localRotation=Quaternion.Euler(angle*Mathf.Rad2Deg,0,0);
                }
            }
            Box("Pedal deck",new Vector3(0,.72f,-.38f),new Vector3(.80f,.074f,.70f),iron);
            Box("Seat spring",new Vector3(0,.85f,-.67f),new Vector3(.15f,.232f,.13f),steel);
            Box("Seat cushion",new Vector3(0,1.00f,-.65f),new Vector3(.46f,.11f,.43f),rubber);
            Box("Seat back",new Vector3(0,1.16f,-.858f),new Vector3(.43f,.27f,.071f),rubber);
            Box("Instrument panel",new Vector3(0,1.252f,.018f),new Vector3(.58f,.27f,.118f),steel);
            for(int i=0;i<3;i++)
            {
                Transform dial=world.Primitive(PrimitiveType.Cylinder,Body,"Instrument dial",new Vector3((i-1)*.152f,1.296f,-.050f),
                    new Vector3(.093f,.007f,.093f),light).transform;
                dial.localRotation=Quaternion.Euler(90f,0,0);
            }
            world.Primitive(PrimitiveType.Cylinder,Body,"Exhaust stack",new Vector3(.261f,1.62f,.72f),
                new Vector3(.072f,.56f,.072f),iron);
            Box("Exhaust cap",new Vector3(.261f,1.917f,.72f),new Vector3(.086f,.021f,.088f),steel);
            Transform steering=new GameObject("Steering wheel").transform;
            steering.SetParent(Body,false);
            steering.localPosition=new Vector3(0,1.365f,-.24f);
            steering.localRotation=Quaternion.Euler(24f,0,0);
            for(int i=0;i<16;i++)
            {
                float angle=i*Mathf.PI/8f;
                Transform segment=world.Box(steering,"Steering rim",new Vector3(Mathf.Cos(angle)*.166f,0,
                    Mathf.Sin(angle)*.166f),new Vector3(.028f,.029f,.072f),rubber);
                segment.localRotation=Quaternion.Euler(0,-angle*Mathf.Rad2Deg,0);
            }
            world.Box(steering,"Spoke",Vector3.zero,new Vector3(.317f,.028f,.027f),iron);
            world.Box(steering,"Spoke",Vector3.zero,new Vector3(.027f,.028f,.271f),iron);

            for(int i=0;i<wheel.Length;i++)
            {
                bool rear=i<2;
                float side=i%2==0?-1f:1f;
                float radius=rear?.579f:.36f, width=rear?.33f:.195f;
                hub[i]=new GameObject("Wheel steering joint").transform;
                hub[i].SetParent(Body,false);
                hub[i].localPosition=new Vector3(side*(rear?.825f:.603f),radius,rear?-.765f:.87f);
                wheel[i]=new GameObject("Rolling tractor wheel").transform;
                wheel[i].SetParent(hub[i],false);
                void Cylinder(string name,float scale,float thickness,float offset,Color tint)
                {
                    Transform circ=world.Primitive(PrimitiveType.Cylinder,wheel[i],name,new Vector3(offset*side,0,0),
                        new Vector3(scale,thickness,scale),tint).transform;
                    circ.localRotation=Quaternion.Euler(0,0,90f);
                }
                Cylinder("Rubber carcass",radius*2f,width*.5f,0f,rubber);
                Cylinder("Painted steel rim",radius*1.12f,.023f,width*.51f,rim);
                Cylinder("Wheel hub",radius*.51f,.036f,width*.56f,steel);
                int treadCount=rear?20:14;
                for(int t=0;t<treadCount;t++)
                {
                    float angle=t*Mathf.PI*2f/treadCount;
                    Transform tread=world.Box(wheel[i],"Tread lug",new Vector3((t%2==0?1:-1)*width*.15f,
                        Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius),new Vector3(width*.79f,.056f,.092f),iron);
                    tread.localRotation=Quaternion.Euler(angle*Mathf.Rad2Deg,(t%2==0?1:-1)*24f,0);
                }
            }

            mower=new GameObject("Front cutting bar").transform;
            mower.SetParent(Body,false);
            mower.localPosition=new Vector3(0,.25f,1.55f);
            world.Box(mower,"Bar spine",Vector3.zero,new Vector3(2.38f,.088f,.16f),iron);
            for(int i=0;i<17;i++)
                world.Box(mower,"Cutter guard",new Vector3(-1.105f+i*.1375f,-.012f,.106f),
                    new Vector3(.086f,.037f,.202f),i%2==0?steel:rim);
            world.Box(mower,"Left safety end",new Vector3(-1.154f,.038f,.04f),new Vector3(.155f,.13f,.19f),paint);
            world.Box(mower,"Right safety end",new Vector3(1.154f,.038f,.04f),new Vector3(.155f,.13f,.19f),paint);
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
            mower.localScale = new Vector3(state.progress.MowerWidth,1f,1f);
            motor.slopeLimit = 37f + state.progress.Rank(FarmSkill.Steering)*4f;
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
            mower.localPosition=new Vector3(0,cutting?.21f:.33f,1.55f);
            trailer?.Follow(Body,speed,delta);
            nextCut-=delta;
            if(!cutting || speed<.35f || nextCut>0f)
                return 0;
            nextCut=.12f;
            var stroke = new HarvestStroke(mower.position,Body.forward,false,1.19f*state.progress.MowerWidth);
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
