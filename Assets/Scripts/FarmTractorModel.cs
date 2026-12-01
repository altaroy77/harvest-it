using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmTractor
    {
        private static readonly Color Enamel = FarmWorld.Hex(0xa6523a);
        private static readonly Color ChippedEnamel = FarmWorld.Hex(0xbb6b50);
        private static readonly Color DarkEnamel = FarmWorld.Hex(0x7d4234);
        private static readonly Color Iron = FarmWorld.Hex(0x57534c);
        private static readonly Color Rubber = FarmWorld.Hex(0x343032);
        private static readonly Color Brass = FarmWorld.Hex(0x9d8760);

        private void BuildBodywork(FarmWorld world)
        {
            Transform Box(string name,Vector3 position,Vector3 size,Color color) => world.Box(Body,name,position,size,color);
            Box("Red chassis rail",new Vector3(0,.66f,.04f),new Vector3(.69f,.207f,2.38f),DarkEnamel);
            Box("Cast iron engine block",new Vector3(0,.944f,.59f),new Vector3(.50f,.47f,.99f),Iron);
            Box("Front axle beam",new Vector3(0,.42f,.87f),new Vector3(1.13f,.11f,.17f),Iron);
            Box("Front weight",new Vector3(0,.57f,1.269f),new Vector3(.50f,.19f,.32f),DarkEnamel);
            Box("Transmission housing",new Vector3(0,.74f,-.41f),new Vector3(.61f,.28f,.42f),Iron);
            BuildBonnet(world);

            for (int i=0; i<8; i++)
            {
                float y=.942f+i*.052f;
                float width=.507f-.047f*Mathf.Pow(Mathf.Abs(i-3.5f)/3.5f,2f);
                Box("Recessed horizontal radiator opening",new Vector3(0,y,1.381f),new Vector3(width,.027f,.019f),Rubber);
                Box("Worn grille lip",new Vector3(0,y-.018f,1.384f),new Vector3(width-.028f,.009f,.009f),ChippedEnamel);
            }
            Color lens=FarmWorld.Hex(0xe4c98d);
            foreach (float side in new[] {-1f,1f})
            {
                Box("Side foothold",new Vector3(side*.472f,.64f,-.40f),new Vector3(.275f,.06f,.46f),Iron);
                for (int i=0; i<6; i++)
                    Box("Footboard grip",new Vector3(side*.47f,.68f,-.61f+i*.078f),new Vector3(.222f,.012f,.026f),Rubber);
                for (int i=0; i<4; i++)
                {
                    Box("Cast cooling rib",new Vector3(side*.263f,1.007f,.23f+i*.184f),new Vector3(.078f,.215f,.127f),Iron*.92f);
                    Box("Rust-red side trim",new Vector3(side*.288f,1.086f,.23f+i*.184f),new Vector3(.049f,.024f,.129f),Brass*.89f);
                }
                world.Primitive(PrimitiveType.Cylinder,Body,"Side fuel filter",new Vector3(side*.284f,.872f,1.066f),
                    new Vector3(.132f,.144f,.132f),Iron);
                var lamp = new GameObject("Round headlamp and bezel").transform;
                lamp.SetParent(Body,false);
                lamp.localPosition=new Vector3(side*.402f,1.235f,1.18f);
                lamp.localRotation=Quaternion.Euler(0,side*6f,0);
                void LampPart(string name,float diameter,float depth,float z,Color color)
                {
                    Transform part=world.Primitive(PrimitiveType.Cylinder,lamp,name,new Vector3(0,0,z),
                        new Vector3(diameter,depth*.5f,diameter),color).transform;
                    part.localRotation=Quaternion.Euler(90f,0,0);
                }
                LampPart("Dark lamp body",.207f,.095f,0,Iron);
                LampPart("Pressed brass bezel",.186f,.043f,.052f,Brass);
                LampPart("Warm headlamp glass",.154f,.023f,.073f,lens);
                BuildFender(world,side);
            }

            Box("Pedal deck",new Vector3(0,.722f,-.385f),new Vector3(.696f,.073f,.67f),Iron);
            world.Primitive(PrimitiveType.Cylinder,Body,"Seat spring",new Vector3(0,.842f,-.67f),
                new Vector3(.153f,.117f,.153f),Iron);
            Transform cushion=Box("Black seat cushion",new Vector3(0,.987f,-.68f),new Vector3(.454f,.123f,.441f),Rubber);
            cushion.localEulerAngles=Vector3.right*-6f;
            Transform seatback=Box("Rolled backrest",new Vector3(0,1.142f,-.877f),new Vector3(.444f,.271f,.078f),Rubber);
            seatback.localEulerAngles=Vector3.right*-12f;
            Box("Backrest welt",new Vector3(0,1.281f,-.90f),new Vector3(.432f,.035f,.055f),Iron);
            Box("Instrument shell",new Vector3(0,1.243f,-.006f),new Vector3(.565f,.263f,.142f),DarkEnamel);
            Box("Dark instrument face",new Vector3(0,1.243f,-.084f),new Vector3(.496f,.206f,.016f),Iron);
            Box("Steering column support",new Vector3(0,1.169f,-.108f),new Vector3(.175f,.069f,.154f),Iron);
            for (int i=0; i<3; i++)
            {
                float x=(i-1)*.142f;
                Transform dial=world.Primitive(PrimitiveType.Cylinder,Body,"Brass instrument dial",new Vector3(x,1.265f,-.103f),
                    new Vector3(.089f,.011f,.089f),Brass).transform;
                dial.localRotation=Quaternion.Euler(90f,0,0);
                var needle=Box("Gauge needle",new Vector3(x,1.265f,-.116f),new Vector3(.009f,.056f,.008f),lens);
                needle.localRotation=Quaternion.Euler(0,0,28f-i*17f);
            }
            world.Primitive(PrimitiveType.Cylinder,Body,"Exhaust collar",new Vector3(.252f,1.514f,.69f),
                new Vector3(.119f,.050f,.119f),DarkEnamel);
            world.Primitive(PrimitiveType.Cylinder,Body,"Tall exhaust stack",new Vector3(.252f,1.710f,.69f),
                new Vector3(.067f,.238f,.067f),Iron);
            Transform tip=world.Primitive(PrimitiveType.Cylinder,Body,"Turned exhaust end",new Vector3(.252f,1.938f,.719f),
                new Vector3(.066f,.055f,.066f),Iron).transform;
            tip.localEulerAngles=Vector3.right*37f;
            BuildSteeringWheel(world);
        }

        private void BuildBonnet(FarmWorld world)
        {
            var hood=new MeshDraft();
            Vector2[] edge =
            {
                new Vector2(-1,-.28f),new Vector2(-1,.03f),new Vector2(-.92f,.25f),new Vector2(-.65f,.43f),
                new Vector2(-.28f,.49f),new Vector2(.28f,.49f),new Vector2(.65f,.43f),new Vector2(.92f,.25f),
                new Vector2(1,.03f),new Vector2(1,-.28f)
            };
            float[] z={.077f,.148f,.249f,1.162f,1.274f,1.345f,1.386f};
            float[] breadth={.264f,.335f,.363f,.361f,.355f,.325f,.273f};
            float[] elevation={1.275f,1.305f,1.337f,1.337f,1.32f,1.29f,1.237f};
            Vector3 Point(int row,int sector)
            {
                Vector2 v=edge[sector];
                return new Vector3(v.x*breadth[row],elevation[row]+v.y*.37f,z[row]);
            }
            for (int row=0; row<z.Length-1; row++)
            for (int i=0; i<edge.Length; i++)
            {
                int next=(i+1)%edge.Length;
                Color tone=Color.Lerp(Enamel,ChippedEnamel,Mathf.Clamp01((edge[i].y+edge[next].y)*.95f));
                hood.Quad(Point(row,i),Point(row,next),Point(row+1,next),Point(row+1,i),tone);
            }
            foreach (int row in new[] {0,z.Length-1})
            for (int i=0; i<edge.Length; i++)
                hood.Triangle(new Vector3(0,elevation[row],z[row]),Point(row,i),Point(row,(i+1)%edge.Length),
                    row==0?Enamel:ChippedEnamel);
            world.ColoredMesh(Body,"Rounded pressed bonnet",hood);
            world.Box(Body,"Radiator casing",new Vector3(0,1.099f,1.351f),new Vector3(.602f,.425f,.046f),Enamel);
            foreach (float side in new[] {-1f,1f})
            {
                world.Box(Body,"Bonnet side seam",new Vector3(side*.357f,1.215f,.688f),
                    new Vector3(.020f,.017f,1.099f),DarkEnamel);
                world.Box(Body,"Bonnet latch",new Vector3(side*.357f,1.237f,.34f),new Vector3(.03f,.056f,.068f),Iron);
            }
        }

        private void BuildFender(FarmWorld world,float side)
        {
            var arch=new MeshDraft();
            Vector3 Point(float angle,float radius,float x) =>
                new Vector3(side*x,.579f+Mathf.Cos(angle)*radius,-.765f+Mathf.Sin(angle)*radius);
            for (int i=0; i<23; i++)
            {
                float a=Mathf.Lerp(-1.59f,1.66f,i/23f), b=Mathf.Lerp(-1.59f,1.66f,(i+1)/23f);
                Color top=Color.Lerp(Enamel,ChippedEnamel,Mathf.Max(0f,Mathf.Cos((a+b)*.5f))*.75f);
                arch.Quad(Point(a,.687f,.60f),Point(b,.687f,.60f),Point(b,.708f,.993f),Point(a,.708f,.993f),top);
                arch.Quad(Point(a,.708f,.993f),Point(b,.708f,.993f),Point(b,.644f,1.007f),Point(a,.644f,1.007f),DarkEnamel);
                arch.Quad(Point(a,.687f,.60f),Point(a,.651f,.601f),Point(b,.651f,.601f),Point(b,.687f,.60f),DarkEnamel);
                arch.Quad(Point(a,.651f,.601f),Point(a,.644f,1.007f),Point(b,.644f,1.007f),Point(b,.651f,.601f),DarkEnamel);
            }
            foreach (float end in new[] {-1.59f,1.66f})
                arch.Quad(Point(end,.687f,.60f),Point(end,.708f,.993f),Point(end,.644f,1.007f),Point(end,.651f,.601f),Enamel);
            world.ColoredMesh(Body,"Pressed curved rear fender",arch);
            world.Box(Body,"Fender stay",new Vector3(side*.596f,.94f,-.82f),new Vector3(.081f,.39f,.154f),DarkEnamel);
        }

        private void BuildSteeringWheel(FarmWorld world)
        {
            var wheelRoot = new GameObject("Three-spoke steering wheel").transform;
            wheelRoot.SetParent(Body,false);
            wheelRoot.SetLocalPositionAndRotation(new Vector3(0,1.413f,-.251f),Quaternion.Euler(-28f,0,0));
            const float radius=.181f;
            Color finish=FarmWorld.Hex(0x514344);
            var steering=new MeshDraft();
            steering.Tube(t=>new Vector3(Mathf.Cos(t*Mathf.PI*2f)*radius,0,Mathf.Sin(t*Mathf.PI*2f)*radius),
                t=>new Vector2(.018f,.016f),Vector3.up,48,10,finish,true);
            for (int i=0; i<3; i++)
            {
                float a=.21f+i*Mathf.PI*2f/3f;
                Vector3 ray = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 across=Vector3.Cross(Vector3.up,ray);
                Vector3 a0=ray*.035f-across*.021f, b0=ray*.172f-across*.010f;
                Vector3 c0=ray*.172f+across*.010f, d0=ray*.035f+across*.021f;
                Vector3 depth=Vector3.down*.012f;
                steering.Quad(a0,b0,c0,d0,finish*.92f);
                steering.Quad(d0+depth,c0+depth,b0+depth,a0+depth,finish*.72f);
                steering.Quad(a0+depth,b0+depth,b0,a0,finish*.81f);
                steering.Quad(c0+depth,d0+depth,d0,c0,finish*.85f);
            }
            world.ColoredMesh(wheelRoot,"Rim and tapered three-spoke casting",steering);
            world.Primitive(PrimitiveType.Cylinder,wheelRoot,"Central wheel button",Vector3.up*.005f,new Vector3(.094f,.027f,.094f),Brass);
            world.Primitive(PrimitiveType.Cylinder,wheelRoot,"Steering column",Vector3.down*.118f,new Vector3(.055f,.126f,.055f),Iron);
            world.Box(wheelRoot,"Lower column mounting plate",Vector3.down*.232f,new Vector3(.163f,.036f,.131f),Brass*.88f);
        }

        private void BuildMower(FarmWorld world)
        {
            var blades=new MeshDraft();
            Color knife=FarmWorld.Hex(0xa2a3a0), edge=FarmWorld.Hex(0xc3bfb3);
            world.Box(mower,"Heavy iron cutter spine",new Vector3(0,.021f,0),new Vector3(2.33f,.081f,.13f),Iron);
            world.Box(mower,"Cutter rail bright edge",new Vector3(0,.006f,.071f),new Vector3(2.23f,.025f,.075f),Brass*.83f);
            for (int i=0; i<17; i++)
            {
                float x=(i-8)*.128f;
                Vector3 a=new Vector3(x-.049f,.022f,.086f), b=new Vector3(x+.049f,.022f,.086f);
                Vector3 tip=new Vector3(x,.007f,.233f);
                blades.Triangle(a,tip,b,knife);
                blades.Triangle(a,a-Vector3.up*.027f,tip,edge);
                blades.Triangle(tip,b-Vector3.up*.027f,b,edge*.88f);
                blades.Triangle(a-Vector3.up*.027f,b-Vector3.up*.027f,tip,Iron);
                blades.Bicone(new Vector3(x,.056f,.037f),Vector3.up*.009f,.019f,Iron*.82f);
            }
            world.ColoredMesh(mower,"Serrated triangular knives and pins",blades);
            foreach (float side in new[] {-1f,1f})
            {
                var guard=world.Box(mower,"Red end guard",new Vector3(side*1.133f,.045f,.059f),
                    new Vector3(.119f,.126f,.263f),Enamel);
                guard.localEulerAngles=new Vector3(-13f,0,side*14f);
                world.Box(mower,"End guard wear strip",new Vector3(side*1.148f,-.008f,.061f),
                    new Vector3(.106f,.024f,.247f),DarkEnamel);
                var link=world.Box(mower,"Raised diagonal mounting link",new Vector3(side*.219f,.225f,-.175f),
                    new Vector3(.079f,.086f,.509f),DarkEnamel);
                link.localEulerAngles=new Vector3(53f,side*16f,0);
                Transform pin=world.Primitive(PrimitiveType.Cylinder,mower,"Mounting link pin",new Vector3(side*.161f,.423f,-.319f),
                    new Vector3(.081f,.046f,.081f),Brass).transform;
                pin.localRotation=Quaternion.Euler(0,0,90f);
            }
            world.Box(mower,"Centre drive housing",new Vector3(0,.101f,-.028f),new Vector3(.231f,.174f,.174f),Iron);
            Transform cap=world.Primitive(PrimitiveType.Cylinder,mower,"Round crank cover",new Vector3(0,.123f,.065f),
                new Vector3(.154f,.024f,.154f),Brass*.75f).transform;
            cap.localRotation=Quaternion.Euler(90f,0,0);
        }
    }
}
