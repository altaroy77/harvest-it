using UnityEngine;

namespace WheatHarvest
{
    internal static class FarmWheel
    {
        internal static void Build(FarmWorld world,Transform root,float radius,float width,float side,int lugs)
        {
            Color rubber=FarmWorld.Hex(0x383633), tread=FarmWorld.Hex(0x464039);
            Color rim=FarmWorld.Hex(0xc8ae7c), iron=FarmWorld.Hex(0x514c42);
            float w=width*.5f;
            var tire = new MeshDraft();
            tire.TurnedProfile(new[]
            {
                new Vector2(-w*.78f,radius*.57f),new Vector2(-w*.96f,radius*.68f),
                new Vector2(-w,radius*.84f),new Vector2(-w*.85f,radius*.95f),new Vector2(-w*.57f,radius),
                new Vector2(w*.57f,radius),new Vector2(w*.85f,radius*.95f),new Vector2(w,radius*.84f),
                new Vector2(w*.96f,radius*.68f),new Vector2(w*.78f,radius*.57f)
            },Vector3.right,40,rubber);
            float step=Mathf.PI*2f/lugs;
            for (int i=0; i<lugs; i++)
            for (int half=-1; half<=1; half+=2)
            {
                float a=i*step+(half==1?.11f*step:0f);
                Vector3 Point(float x,float angle,float height) =>
                    new Vector3(x,Mathf.Cos(angle)*height,Mathf.Sin(angle)*height);
                float inner=half*w*.075f, outer=half*w*.96f;
                Vector3 a0=Point(inner,a,radius*.975f), a1=Point(inner,a,radius+width*.092f);
                Vector3 b0=Point(outer,a+step*.38f,radius*.893f), b1=Point(outer,a+step*.38f,radius*.971f);
                Vector3 c0=Point(outer,a+step*.60f,radius*.895f), c1=Point(outer,a+step*.60f,radius*.968f);
                Vector3 d0=Point(inner,a+step*.22f,radius*.974f), d1=Point(inner,a+step*.22f,radius+width*.076f);
                tire.Quad(a1,b1,c1,d1,tread);
                tire.Quad(a0,b0,b1,a1,tread*.79f);
                tire.Quad(b0,c0,c1,b1,tread*.88f);
                tire.Quad(c0,d0,d1,c1,tread*.85f);
                tire.Quad(d0,a0,a1,d1,tread*.80f);
            }
            world.ColoredMesh(root,"Rounded rubber with chevron lugs",tire);

            void Cylinder(string name,float diameter,float depth,float x,Color color)
            {
                Transform part=world.Primitive(PrimitiveType.Cylinder,root,name,new Vector3(x,0,0),
                    new Vector3(diameter,depth*.5f,diameter),color).transform;
                part.localRotation=Quaternion.Euler(0,0,90f);
            }
            Cylinder("Cream pressed wheel rim",radius*1.23f,width*.79f,0f,rim);
            Cylinder("Recessed rim dish",radius*.995f,.026f,side*w*.81f,rim*.79f);
            Cylinder("Axle hub cap",radius*.44f,.074f,side*w*.91f,iron);
            Cylinder("Grease cap",radius*.22f,.041f,side*(w*.92f+.035f),rim*.89f);
            var bolts=new MeshDraft();
            for (int i=0; i<5; i++)
            {
                float a=i*Mathf.PI*2f/5f;
                bolts.Bicone(new Vector3(side*(w*.83f+.014f),Mathf.Cos(a)*radius*.31f,Mathf.Sin(a)*radius*.31f),
                    Vector3.right*(side*.012f),radius*.037f,iron);
            }
            world.ColoredMesh(root,"Wheel nuts",bolts);
        }
    }
}
