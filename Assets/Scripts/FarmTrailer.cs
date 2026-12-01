using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmTrailer
    {
        private readonly Transform body;
        private readonly Transform[] wheels = new Transform[2], wheat = new Transform[12];
        private float angle, wheelTurn;
        private const float WheelRadius = .30f, DrawbarLength = 1.53f;

        internal FarmTrailer(FarmWorld world, Transform tractor)
        {
            body = new GameObject("Wooden harvest trailer").transform;
            body.SetParent(tractor.parent,false);
            Color wood = FarmWorld.Hex(0xa77546), edge = FarmWorld.Hex(0x737054);
            Color steel = FarmWorld.Hex(0x44483d);
            world.Box(tractor,"Rear hitch receiver",new Vector3(0,.37f,-1.13f),new Vector3(.18f,.12f,.33f),steel);
            world.Box(body,"Underframe",Vector3.up*.39f,new Vector3(1.22f,.13f,1.97f),steel);
            world.Box(body,"Axle",Vector3.up*WheelRadius,new Vector3(1.83f,.11f,.11f),steel);
            world.BuildingBox(body,"Bed",Vector3.up*.50f,new Vector3(1.38f,.085f,1.91f),wood,BuildingFinish.Timber);
            for (int i=0; i<3; i++)
            {
                float y = .603f+i*.133f;
                Color board = Color.Lerp(wood,FarmWorld.Hex(0xc79962),i*.25f);
                foreach (float side in new[] {-1f,1f})
                {
                    world.BuildingBox(body,"Side plank",new Vector3(side*.685f,y,0),new Vector3(.075f,.125f,1.91f),
                        board,BuildingFinish.Timber);
                    world.BuildingBox(body,"End plank",new Vector3(0,y,side*.92f),new Vector3(1.32f,.125f,.067f),
                        board*.94f,BuildingFinish.Timber);
                }
            }
            var pins=new MeshDraft();
            for (int i=0; i<2; i++)
            {
                float side = i==0 ? -1f : 1f;
                world.Box(body,"Olive edge of the chassis",new Vector3(side*.727f,.494f,0),
                    new Vector3(.061f,.081f,1.98f),edge);
                for (int j=-1; j<=1; j++)
                {
                    world.Box(body,"Riveted stake",new Vector3(side*.73f,.675f,j*.81f),new Vector3(.06f,.49f,.11f),edge);
                    for (int pin=0; pin<3; pin++)
                        pins.Bicone(new Vector3(side*.761f,.542f+pin*.136f,j*.81f),
                            Vector3.right*(side*.008f),.018f,steel*.85f);
                }
                world.Box(body,"Tailgate strap",new Vector3(side*.535f,.69f,-.964f),new Vector3(.067f,.416f,.038f),edge);
                world.Box(body,"Tailgate catch",new Vector3(side*.563f,.756f,-.993f),new Vector3(.137f,.061f,.052f),steel);
                var tow = world.Box(body,"Drawbar",new Vector3(side*.22f,.37f,1.21f),new Vector3(.086f,.10f,.78f),edge);
                tow.localRotation=Quaternion.Euler(0,-side*37f,0);
                wheels[i]=new GameObject("Trailer wheel").transform;
                wheels[i].SetParent(body,false);
                wheels[i].localPosition=new Vector3(side*.83f,WheelRadius,0);
                FarmWheel.Build(world,wheels[i],WheelRadius,.196f,side,16);
            }
            world.ColoredMesh(body,"Stake rivets",pins);
            var coupling = new MeshDraft();
            coupling.Tube(t=>new Vector3(Mathf.Cos(t*Mathf.PI*2f)*.078f,.402f,
                    DrawbarLength+.082f*Mathf.Sin(t*Mathf.PI*2f)),
                t=>Vector2.one*.016f,Vector3.up,28,8,edge,true);
            world.ColoredMesh(body,"Forged drawbar eye",coupling);
            for (int i=0; i<wheat.Length; i++)
            {
                wheat[i] = world.Bundle(body,"Loose wheat in the trailer");
                wheat[i].localPosition = new Vector3((i%3-1)*.29f,.74f+(i/6)*.19f,((i/3)%2-.5f)*.55f);
                wheat[i].localRotation = Quaternion.Euler(90f,12f*(i%3-1),0f);
                wheat[i].localScale = new Vector3(.86f,1f,.82f);
            }
            angle=tractor.eulerAngles.y;
            Follow(tractor,0f,0f);
        }

        internal void ShowCargo(int units, int capacity)
        {
            int visible = Mathf.CeilToInt(units * wheat.Length / (float)capacity);
            for (int i=0; i<wheat.Length; i++)
                if (wheat[i].gameObject.activeSelf != (i < visible))
                    wheat[i].gameObject.SetActive(i < visible);
        }

        internal void Follow(Transform tractor, float velocity, float delta)
        {
            float tractorAngle = tractor.eulerAngles.y;
            angle = Mathf.MoveTowardsAngle(angle,tractorAngle,Mathf.Abs(velocity)*80f*delta);
            angle = tractorAngle + Mathf.Clamp(Mathf.DeltaAngle(tractorAngle,angle),-45f,45f);
            Quaternion turn = Quaternion.Euler(0,angle,0);
            Vector3 hitch = tractor.TransformPoint(0,.37f,-1.23f);
            Vector3 forward = turn*Vector3.forward, right=turn*Vector3.right;
            Vector3 at = FarmLandscape.OnGround(hitch-forward*DrawbarLength,.012f);
            Vector3 left = FarmLandscape.OnGround(at-right*.80f);
            Vector3 rightEdge = FarmLandscape.OnGround(at+right*.80f);
            Vector3 rear = FarmLandscape.OnGround(at-forward*.91f);
            Vector3 front = FarmLandscape.OnGround(at+forward*.91f);
            Vector3 up = Vector3.Cross(front-rear,rightEdge-left).normalized;
            body.SetPositionAndRotation(at,Quaternion.LookRotation(front-rear,up));
            wheelTurn += velocity*delta*Mathf.Rad2Deg/WheelRadius;
            foreach (Transform wheel in wheels)
                wheel.localRotation = Quaternion.Euler(wheelTurn,0,0);
        }
    }
}
