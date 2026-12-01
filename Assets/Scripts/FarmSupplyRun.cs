using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmSupplyRun
    {
        private static readonly float Entry = DeliveryVan.RoadDistance(-145f), Turn = DeliveryVan.RoadDistance(-68f),
            Unload = DeliveryVan.RoadDistance(-56.85f), Exit = DeliveryVan.RoadDistance(-159f);
        private readonly DeliveryVan courier;
        private readonly Rigidbody box;
        private readonly AudioSource engine, effects;
        private readonly AudioClip skid, latch, impact;
        private readonly Transform[] dust = new Transform[9];
        private readonly Vector3 dropSite;
        private float time;
        private bool moving, launched, skidded, closed;
        internal FarmBox Parcel { get; }
        internal bool OnRoad => moving;

        internal FarmSupplyRun(FarmWorld world, Transform parent, FarmState state)
        {
            courier = new DeliveryVan(world,parent,false);
            courier.Body.name = "Farm supply courier";
            engine = Source(courier.Body,.53f,72f);
            engine.loop = true;
            engine.clip = Resources.Load<AudioClip>("FarmAudio/Engine");
            effects = Source(courier.Body,.78f,53f);
            skid = Resources.Load<AudioClip>("FarmAudio/CourierSkid");
            latch = Resources.Load<AudioClip>("FarmAudio/Latch");
            impact = Resources.Load<AudioClip>("FarmAudio/Sack");
            dropSite = FarmLandscape.OnGround(new Vector3(-53.74f,0,-26.73f),.15f);
            Transform parcel = new GameObject("Scythe delivery box").transform;
            parcel.SetParent(parent,false);
            Color cardboard=FarmWorld.Hex(0xaf8456), seam=FarmWorld.Hex(0x816341), paper=FarmWorld.Hex(0xe4cc99);
            world.Box(parcel,"Cardboard carton",Vector3.zero,new Vector3(1.03f,.25f,.37f),cardboard);
            world.Box(parcel,"Cardboard lid",new Vector3(0,.122f,0),new Vector3(1.035f,.023f,.373f),seam);
            for(int i=0;i<2;i++)
            {
                float x=i==0?-.295f:.295f;
                world.Box(parcel,"Gummed paper tape",new Vector3(x,.139f,0),new Vector3(.087f,.011f,.378f),paper);
                world.Box(parcel,"Folded tape",new Vector3(x,0,.187f),new Vector3(.087f,.252f,.011f),paper);
            }
            world.Box(parcel,"Postal delivery label",new Vector3(.073f,.143f,.015f),new Vector3(.272f,.008f,.155f),paper);
            for(int i=0;i<4;i++)
                world.Box(parcel,"Label ink",new Vector3(.074f,.148f,-.044f+i*.032f),new Vector3(.164f-i*.018f,.002f,.009f),seam);
            var collider=parcel.gameObject.AddComponent<BoxCollider>();
            collider.size=new Vector3(1.04f,.263f,.38f);
            box=parcel.gameObject.AddComponent<Rigidbody>();
            box.mass=2.3f;
            box.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            box.interpolation=RigidbodyInterpolation.Interpolate;
            box.linearDamping=.25f;
            box.angularDamping=1.35f;
            Parcel=new FarmBox(box,collider,HandBox.ScytheParcel);
            for(int i=0;i<dust.Length;i++)
            {
                dust[i]=world.Primitive(PrimitiveType.Sphere,parent,"Courtyard dust",Vector3.zero,Vector3.one,
                    FarmWorld.Hex(i%2==0?0xc6ad84:0xd3be95)).transform;
                dust[i].gameObject.SetActive(false);
            }
            if(state.scytheDelivery == ScytheDelivery.AtDoor)
            {
                PlaceBox();
                Parcel.Restore(world.RaiseBarnProp(state.parcelPose,.151f));
            }
            else
                parcel.gameObject.SetActive(false);
        }

        internal bool Tick(FarmState state,float delta)
        {
            if(state.scytheDelivery == ScytheDelivery.Ordered && !moving && state.delivery.phase != VanPhase.Approaching)
            {
                time = 0f;
                moving = true;
                launched = skidded = closed = false;
                courier.Body.gameObject.SetActive(true);
                if(engine.clip != null)
                    engine.Play();
            }
            if(!moving)
                return false;
            time += delta;
            const float turnStart=5.1f, stop=6.9f, leave=7.24f, exit=11.15f;
            float turn=Mathf.InverseLerp(turnStart,stop,time);
            float departure=Mathf.InverseLerp(leave,exit,time);
            float distance, rotation, angle, spin;
            if(time<turnStart)
            {
                float i=Mathf.InverseLerp(0,turnStart,time);
                distance=Mathf.Lerp(Entry,Turn,i);
                rotation=0f;
                angle=.6f;
                spin=-time*835f;
            }
            else if(time<leave)
            {
                float glide=1f-Mathf.Pow(1f-turn,2.1f);
                distance=Mathf.Lerp(Turn,Unload,glide);
                rotation=-Mathf.SmoothStep(0f,180f,turn);
                angle=Mathf.Sin(turn*Mathf.PI)*8.2f;
                spin=-turn*740f;
            }
            else
            {
                float accelerate=departure*departure;
                distance=Mathf.Lerp(Unload,Exit,accelerate);
                rotation=-180f;
                angle=-Mathf.Sin(departure*Mathf.PI)*3.1f;
                spin=-1000f-(time-leave)*1670f;
            }
            float doors=101f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(5.71f,6.27f,time))
                *(1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(6.91f,7.23f,time)));
            Vector3 position=DeliveryVan.RoadPosition(distance);
            position.z+=.46f*Mathf.Sin(turn*Mathf.PI);
            courier.CourierPose(position,DeliveryVan.RoadHeading(distance)+rotation,angle,doors,spin);
            engine.pitch=.94f + (time>=leave?.24f*Mathf.Sin(Mathf.Clamp01(departure*1.35f)*Mathf.PI):0f);
            if(!skidded && time>=5.2f)
            {
                skidded=true;
                Play(skid,.83f);
            }
            if(!closed && time>=7.14f)
            {
                closed=true;
                Play(latch,.72f);
                Play(skid,.58f);
            }
            bool delivered=false;
            if(!launched && time>=6.05f && time<6.58f)
            {
                float slide=Mathf.Pow(Mathf.InverseLerp(6.05f,6.58f,time),1.6f);
                if(!box.gameObject.activeSelf)
                {
                    box.gameObject.SetActive(true);
                    box.collisionDetectionMode=CollisionDetectionMode.Discrete;
                    box.isKinematic=true;
                }
                box.position=courier.Body.TransformPoint(new Vector3(0,1.055f,Mathf.Lerp(-1.68f,-2.62f,slide)));
                box.rotation=courier.Body.rotation*Quaternion.Euler(0,12f,-4f);
            }
            if(!launched && time>=6.58f)
            {
                launched=true;
                Vector3 start=courier.Body.TransformPoint(new Vector3(0,1.10f,-2.62f));
                box.position=start;
                box.rotation=courier.Body.rotation*Quaternion.Euler(8f,12f,-8f);
                box.gameObject.SetActive(true);
                box.isKinematic=false;
                box.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                const float arc=.68f;
                box.linearVelocity=(dropSite-start)/arc + Vector3.up*(.5f*9.81f*arc);
                box.angularVelocity=new Vector3(1.45f,3.8f,1.0f);
            }
            if(state.scytheDelivery == ScytheDelivery.Ordered && time>=7.4f)
            {
                state.scytheDelivery=ScytheDelivery.AtDoor;
                if((box.position-dropSite).sqrMagnitude>4f)
                    PlaceBox();
                Play(impact,.48f);
                delivered=true;
            }
            PaintDust(time);
            if(time>=exit)
            {
                courier.Body.gameObject.SetActive(false);
                engine.Stop();
                moving=false;
            }
            return delivered;
        }

        internal void Mute(bool value) => engine.mute=effects.mute=value;

        internal void Pause(bool pause)
        {
            if(pause) { engine.Pause(); effects.Pause(); }
            else { engine.UnPause(); effects.UnPause(); }
        }

        private void PlaceBox()
        {
            box.gameObject.SetActive(true);
            Parcel.Release(dropSite,Quaternion.Euler(0,15f,0),Vector3.zero);
        }

        private void Play(AudioClip clip,float volume)
        {
            if(clip!=null) effects.PlayOneShot(clip,volume);
        }

        private void PaintDust(float elapsed)
        {
            for(int i=0;i<dust.Length;i++)
            {
                float start=6.05f+i*.105f;
                float age=elapsed-start;
                bool show=age>0f && age<1.6f;
                dust[i].gameObject.SetActive(show);
                if(!show)
                    continue;
                float x=Mathf.Lerp(-60.5f,-56.5f,i/(float)(dust.Length-1))-.37f*age;
                Vector3 p=FarmLandscape.OnGround(new Vector3(x,0,-25.9f+(i%3)*.52f));
                dust[i].position=p+Vector3.up*(.16f+.57f*age);
                float size=Mathf.Sin(age/1.6f*Mathf.PI)*(.38f + (i%3)*.05f);
                dust[i].localScale=new Vector3(size*1.7f,size*.59f,size);
            }
        }


        private static AudioSource Source(Transform parent,float volume,float range)
        {
            var audio=parent.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake=false;
            audio.spatialBlend=1f;
            audio.minDistance=5.5f;
            audio.maxDistance=range;
            audio.rolloffMode=AudioRolloffMode.Linear;
            audio.dopplerLevel=0f;
            audio.volume=volume;
            return audio;
        }
    }
}
