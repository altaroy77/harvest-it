using System.Collections.Generic;
using UnityEngine;

namespace WheatHarvest
{
    internal sealed class DeliveryVan
    {
        internal const float DoorTime = .30f;
        private static readonly Vector2 Yard = new Vector2(-43f, -23.8f);
        private readonly Route arrival = new Route(new Vector2(-196f,-85f), new Vector2(-147f,-65f),
            new Vector2(-109f,-53f), new Vector2(-78f,-37f), new Vector2(-54f,-26f), Yard);
        private readonly Route departure = new Route(Yard, new Vector2(-21f,-21f), new Vector2(17f,-22f),
            new Vector2(61f,-30f), new Vector2(111f,-31f), new Vector2(161f,-21f));

        private readonly FarmWorld world;
        private readonly Transform body;
        private readonly Transform[] doors = new Transform[2], wheels = new Transform[4];
        private readonly Vector3[] wheelCenters = new Vector3[4];
        private readonly Transform[,] parcels = new Transform[12, 4];
        private readonly int[] displayedCargo = { -1, -1, -1, -1 };

        internal Transform Body => body;
        internal Vector3 Tail => body.TransformPoint(new Vector3(0f, .4f, -2.68f));
        internal bool Moving { get; private set; }
        internal float Pace { get; private set; }

        internal void CourierPose(Vector3 position, float heading, float lean, float doorAngle, float wheelSpin)
        {
            body.gameObject.SetActive(true);
            Quaternion facing=Quaternion.Euler(0,heading,0);
            Vector3 axis=facing*Vector3.forward*1.52f;
            Vector3 front=FarmLandscape.OnGround(position+axis);
            Vector3 back=FarmLandscape.OnGround(position-axis);
            Vector3 midpoint=(front+back)*.5f;
            body.SetPositionAndRotation(new Vector3(position.x,midpoint.y+.018f,position.z),
                Quaternion.LookRotation(front-back)*Quaternion.Euler(0,0,lean));
            for(int i=0;i<doors.Length;i++)
                doors[i].localRotation=Quaternion.Euler(0,i==0?doorAngle:-doorAngle,0);
            for(int i=0;i<wheels.Length;i++)
            {
                Vector3 contact=body.TransformPoint(wheelCenters[i]-Vector3.up*.414f);
                float adjust=Mathf.Clamp(FarmLandscape.Height(contact.x,contact.z)-contact.y,-.31f,.31f);
                wheels[i].localPosition=wheelCenters[i]+body.InverseTransformDirection(Vector3.up*adjust);
                wheels[i].localRotation=Quaternion.Euler(wheelSpin,0,0);
            }
        }

        internal DeliveryVan(FarmWorld world, Transform parent)
        {
            this.world = world;
            body = new GameObject("Market delivery van").transform;
            body.SetParent(parent, false);
            Color moss = FarmWorld.Hex(0x567971), shade = FarmWorld.Hex(0x37534f);
            Color cream = FarmWorld.Hex(0xe4c991), pale = FarmWorld.Hex(0xf3dfac);
            Color rubber = FarmWorld.Hex(0x343936), steel = FarmWorld.Hex(0x555f5d);
            Color window = FarmWorld.Hex(0x567e91), lamp = FarmWorld.Hex(0xf9dda2);
            Transform Box(Transform root, string name, float x, float y, float z, float w, float h, float l, Color color,
                bool solid = false) => world.Box(root, name, new Vector3(x,y,z), new Vector3(w,h,l), color, solid);

            Box(body, "Frame", 0,.64f,0,1.79f,.25f,4.65f, steel, true);
            Box(body, "Cargo floor", 0,.79f,-1.03f,1.82f,.16f,2.58f, shade, true);
            Box(body, "Cargo headboard", 0,1.57f,.23f,1.89f,1.50f,.10f, cream, true);
            Box(body, "Cargo roof", 0,2.34f,-1.05f,1.98f,.15f,2.70f, pale);
            for (int i = 0; i < 10; i++)
                world.BuildingBox(body, "Bed slat", new Vector3(-.774f+i*.172f,.879f,-1.04f),
                    new Vector3(.163f,.029f,2.55f), FarmWorld.Hex(i%3==0?0xaa8e68:0x9b805f), BuildingFinish.Timber);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Box(body, "Panel", side*.92f,1.57f,-1.06f,.11f,1.50f,2.62f, cream, true);
                Box(body, "Painted stripe", side*.983f,1.12f,-1.06f,.019f,.125f,2.63f, moss);
                Box(body, "Roof trim", side*.96f,2.261f,-1.06f,.07f,.04f,2.65f, FarmWorld.Hex(0xc1aa79));
                for(int rail=0;rail<3;rail++)
                    world.BuildingBox(body,"Interior cargo rail",new Vector3(side*.85f,1.035f+rail*.24f,-1.055f),
                        new Vector3(.044f,.095f,2.56f),FarmWorld.Hex(0xb4986f),BuildingFinish.Timber);
                doors[i] = new GameObject(i == 0 ? "Left cargo door" : "Right cargo door").transform;
                doors[i].SetParent(body, false);
                doors[i].localPosition = new Vector3(side*.93f,0f,-2.36f);
                Box(doors[i], "Rear door", -side*.449f,1.57f,-.04f,.886f,1.47f,.09f, cream);
                Box(doors[i], "Door panel", -side*.449f,1.60f,-.089f,.70f,1.18f,.024f, pale);
                Box(doors[i], "Handle", -side*.78f,1.37f,-.111f,.12f,.044f,.058f, steel);
                Box(body, "Tail light", side*.75f,.805f,-2.385f,.19f,.15f,.07f, FarmWorld.Hex(0xb75646));
            }
            Box(body, "Rear bumper", 0,.565f,-2.43f,1.93f,.15f,.17f, steel);
            Box(body, "Bonnet", 0,1.02f,1.73f,1.77f,.54f,1.42f, moss, true);
            Box(body, "Cab hood lip", 0,1.26f,1.93f,1.63f,.08f,.96f, moss);
            Box(body, "Cab lower", 0,1.055f,.84f,1.79f,.60f,1.29f, moss);
            Box(body, "Cab roof", 0,2.104f,.77f,1.69f,.14f,1.23f, shade);
            Box(body, "Firewall", 0,1.67f,.27f,1.70f,.85f,.12f, shade, true);

            var glass = new MeshDraft();
            glass.Quad(new Vector3(-.77f,1.375f,1.61f), new Vector3(.77f,1.375f,1.61f),
                new Vector3(.765f,2.043f,1.365f), new Vector3(-.765f,2.043f,1.365f),
                window, window, FarmWorld.Hex(0xacc4c5), FarmWorld.Hex(0x9ebcca));
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -.826f : .826f;
                glass.Quad(new Vector3(x,1.375f,.29f), new Vector3(x,1.375f,1.60f),
                    new Vector3(x,2.035f,1.355f), new Vector3(x,2.035f,.29f),
                    FarmWorld.Hex(0x4b6c7d), window, FarmWorld.Hex(0x9ebcca), FarmWorld.Hex(0x8eabb6));
                Transform pillar = Box(body, "Windshield upright", x*.945f,1.716f,1.489f,.065f,.74f,.067f, shade);
                pillar.localRotation = Quaternion.Euler(-20f,0f,0f);
                Box(body, "Side mirror", x*1.23f,1.56f,1.42f,.16f,.19f,.095f, steel);
                Box(body, "Side handle", x*1.09f,1.26f,.57f,.025f,.042f,.16f, shade);
                Box(body, "Headlamp socket", x*.81f,1.02f,2.456f,.30f,.24f,.09f, shade);
                Box(body, "Headlamp", x*.81f,1.027f,2.506f,.24f,.16f,.034f, lamp);
                Box(body, "Indicator", x*.943f,.845f,2.465f,.12f,.095f,.04f, FarmWorld.Hex(0xc99655));
            }
            world.ColoredMesh(body,"Cab glass",glass);
            Box(body, "Front bumper", 0,.59f,2.472f,1.91f,.16f,.20f, steel);
            Box(body, "Grille backing", 0,.99f,2.457f,.81f,.25f,.047f, shade);
            for (int i = 0; i < 4; i++)
                Box(body, "Grille bar", 0,.903f+i*.054f,2.485f,.77f,.023f,.033f, steel);
            Box(body, "Front plate", 0,.633f,2.587f,.33f,.097f,.033f, pale);

            for (int i = 0; i < wheels.Length; i++)
            {
                float side = (i & 1) == 0 ? -1f : 1f;
                wheels[i] = new GameObject("Wheel axle").transform;
                wheels[i].SetParent(body, false);
                wheelCenters[i] = new Vector3(side*.893f, .413f, i < 2 ? -1.43f : 1.53f);
                wheels[i].localPosition = wheelCenters[i];
                Transform tire = world.Primitive(PrimitiveType.Cylinder, wheels[i], "Rubber tire", Vector3.zero,
                    new Vector3(.824f,.121f,.824f), rubber).transform;
                tire.localRotation = Quaternion.Euler(0,0,90);
                Transform hub = world.Primitive(PrimitiveType.Cylinder, wheels[i], "Hubcap", Vector3.right * (side*.132f),
                    new Vector3(.49f,.026f,.49f), steel).transform;
                hub.localRotation = tire.localRotation;
                Box(wheels[i], "Hub bolt", side*.161f,.063f,0f,.023f,.062f,.052f, pale);
            }

            body.gameObject.SetActive(false);
        }

        internal void Sync(FarmDelivery delivery, float delta)
        {
            VanPhase phase = delivery.phase;
            Moving = phase == VanPhase.Approaching || (phase == VanPhase.Leaving && delivery.seconds >= DoorTime);
            bool present = phase == VanPhase.Parked || phase == VanPhase.Leaving || phase == VanPhase.Approaching;
            if (body.gameObject.activeSelf != present)
                body.gameObject.SetActive(present);
            if (!present)
                return;

            Route path = phase == VanPhase.Leaving ? departure : arrival;
            float fraction = phase switch
            {
                VanPhase.Approaching => 1f - Mathf.Pow(1f - delivery.seconds / FarmDelivery.ApproachTime, 1.36f),
                VanPhase.Leaving => Mathf.Pow(Mathf.InverseLerp(DoorTime,FarmDelivery.ExitTime,delivery.seconds),1.32f),
                _ => 1f
            };
            Pace = phase == VanPhase.Approaching ? Mathf.InverseLerp(1f,.88f,fraction)
                : Mathf.InverseLerp(0f,.23f,fraction);

            float progress = fraction * path.Length;
            Vector3 at = path.At(progress);
            Vector3 behind = path.At(progress - 1.35f), ahead = path.At(progress + 1.35f);
            body.SetPositionAndRotation(at, Quaternion.LookRotation(ahead - behind, Vector3.up));
            float spin = ((phase == VanPhase.Leaving ? arrival.Length : 0f) + progress) * Mathf.Rad2Deg / .415f;
            foreach (Transform wheel in wheels)
                wheel.localRotation = Quaternion.Euler(spin,0,0);
            for (int i = 0; i < doors.Length; i++)
            {
                float swing = phase == VanPhase.Parked ? (i == 0 ? 107f : -107f) : 0f;
                doors[i].localRotation = Quaternion.RotateTowards(doors[i].localRotation, Quaternion.Euler(0,swing,0), delta*380f);
            }
            bool cargoChanged=false;
            for(int product=0;product<displayedCargo.Length;product++)
            {
                cargoChanged|=displayedCargo[product]!=delivery.cargo[product];
                displayedCargo[product]=delivery.cargo[product];
            }
            if(cargoChanged)
                ShowParcels();
        }

        private void ShowParcels()
        {
            foreach(Transform parcel in parcels)
                if(parcel!=null)
                    parcel.gameObject.SetActive(false);

            int slot=0;
            for(int row=0;row<parcels.GetLength(0) && slot<parcels.GetLength(0);row++)
            for(int i=0;i<displayedCargo.Length && slot<parcels.GetLength(0);i++)
            {
                int quantityPerSlot=i==0?6*FarmState.CellsPerSite:4;
                int remaining=displayedCargo[i]-row*quantityPerSlot;
                if(remaining<=0)
                    continue;
                var product=(Product)i;
                Transform parcel=parcels[slot,i];
                if(parcel==null)
                {
                    parcel=world.ParcelModel(body,product,$"Loaded {product}");
                    bool straw=product==Product.Wheat || product==Product.Bundle;
                    parcel.localPosition=new Vector3(-.53f+.53f*(slot%3),straw?1.01f:1.04f,-1.87f+.49f*(slot/3));
                    parcel.localRotation=straw?Quaternion.Euler(82f,12f+slot%3*13f,slot%2*13f):Quaternion.Euler(0,slot%3*21f,0);
                    parcels[slot,i]=parcel;
                }
                float fullness=Mathf.Sqrt(Mathf.Clamp01(remaining/(float)quantityPerSlot));
                parcel.localScale=Vector3.one*Mathf.Lerp(.48f,.80f,fullness);
                parcel.gameObject.SetActive(true);
                slot++;
            }
        }

        private sealed class Route
        {
            private readonly List<Vector3> samples = new List<Vector3>();
            private readonly List<float> lengths = new List<float>();
            internal float Length => lengths[lengths.Count - 1];

            internal Route(params Vector2[] knots)
            {
                for (int i = 0; i < knots.Length - 1; i++)
                {
                    Vector2 b = knots[i], c = knots[i + 1];
                    Vector2 a = i == 0 ? b : knots[i - 1];
                    Vector2 d = i + 2 < knots.Length ? knots[i + 2] : c;
                    int count = Mathf.CeilToInt(Vector2.Distance(b,c));
                    for (int j = 0; j < count; j++)
                        Sample(FarmPlan.Catmull(a,b,c,d,(float)j/count));
                }
                Sample(knots[knots.Length - 1]);
            }

            private void Sample(Vector2 p)
            {
                Vector3 point = FarmLandscape.OnGround(new Vector3(p.x,0f,p.y), .007f);
                lengths.Add(samples.Count == 0 ? 0f : Length + Vector3.Distance(samples[samples.Count - 1],point));
                samples.Add(point);
            }

            internal Vector3 At(float metres)
            {
                int index = lengths.BinarySearch(Mathf.Clamp(metres,0f,Length));
                if (index >= 0)
                    return samples[index];
                index = ~index;
                return Vector3.Lerp(samples[index - 1],samples[index],
                    Mathf.InverseLerp(lengths[index - 1], lengths[index],metres));
            }
        }
    }
}
