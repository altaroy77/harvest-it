using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private void BuildBreadOven()
        {
            Transform oven=Group(root,"Bakery oven",FarmLandscape.OnGround(FarmPlan.Bakery+new Vector3(.13f,0,-2.94f)));
            Color brick=Hex(0xad674c), darkBrick=Hex(0x87513d), mortar=Hex(0xb59a7d), stone=Hex(0xab967a);
            Color forged=Hex(0x4c4940), worn=Hex(0x77705e);
            var collision=oven.gameObject.AddComponent<BoxCollider>();
            collision.center=new Vector3(0,.638f,0);
            collision.size=new Vector3(1.30f,1.26f,.88f);
            BuildingBox(oven,"Stone foot of the oven",new Vector3(0,.091f,0),new Vector3(1.29f,.182f,.88f),
                stone,BuildingFinish.Stone);
            Box(oven,"Mortared base",new Vector3(0,.393f,0),new Vector3(1.259f,.45f,.878f),mortar);
            var masonry=new MeshDraft();
            for (int row=0; row<5; row++)
            {
                float lower=.167f+row*.088f, upper=lower+.076f;
                for (int tile=0; tile<6; tile++)
                {
                    float a=Mathf.Max(-.64f,-.64f+(tile-(row%2)*.5f)*.254f);
                    float b=Mathf.Min(.64f,-.64f+(tile+1-(row%2)*.5f)*.254f-.009f);
                    if (b<=a+.01f)
                        continue;
                    Color tone=Color.Lerp(brick,darkBrick,WheatField.Noise(row*9+tile,901)*.56f);
                    masonry.Quad(new Vector3(a,lower,-.444f),new Vector3(b,lower,-.444f),
                        new Vector3(b,upper,-.444f),new Vector3(a,upper,-.444f),tone);
                }
                for (int g=0; g<5; g++)
                {
                    float a=Mathf.Max(-.438f,-.438f+(g-(row%2)*.5f)*.22f);
                    float b=Mathf.Min(.438f,-.438f+(g+1-(row%2)*.5f)*.22f-.008f);
                    if (b<=a+.01f)
                        continue;
                    Color tone=Color.Lerp(brick,darkBrick,WheatField.Noise(row*8+g,902)*.49f);
                    foreach (float side in new[] {-.636f,.636f})
                        masonry.Quad(new Vector3(side,lower,a),new Vector3(side,lower,b),
                            new Vector3(side,upper,b),new Vector3(side,upper,a),tone);
                }
            }
            Box(oven,"Limestone baking ledge",new Vector3(0,.624f,-.048f),new Vector3(1.38f,.108f,1.028f),stone);

            Vector3 Vault(float angle,float z,float scale = 1f) =>
                new Vector3(Mathf.Cos(angle)*.632f*scale,.677f+Mathf.Sin(angle)*.562f*scale,z);
            const int archSteps=18;
            for (int j=0; j<archSteps; j++)
            {
                float a=j*Mathf.PI/archSteps, b=(j+1)*Mathf.PI/archSteps;
                foreach (float face in new[] {-.46f,.46f})
                    masonry.Triangle(new Vector3(0,.677f,face),Vault(a,face),Vault(b,face),darkBrick);
                masonry.Quad(Vault(a,-.46f,.993f),Vault(b,-.46f,.993f),Vault(b,.46f,.993f),Vault(a,.46f,.993f),mortar*.92f);
                for (int strip=0; strip<6; strip++)
                {
                    float from=-.47f+strip*.156f, to=from+.145f;
                    Color tone=Color.Lerp(brick,Hex(0xc28661),WheatField.Noise(j*8+strip,917)*.65f);
                    masonry.Quad(Vault(a+.009f,from),Vault(b-.009f,from),Vault(b-.009f,to),Vault(a+.009f,to),tone);
                }
            }

            Vector3 Mouth(float angle,float width,float rise,float z) =>
                new Vector3(Mathf.Cos(angle)*width,.796f+Mathf.Sin(angle)*rise,z);
            for (int j=0; j<12; j++)
            {
                float a=(j+.028f)*Mathf.PI/12f,b=(j+.972f)*Mathf.PI/12f;
                Color tone=Color.Lerp(brick,Hex(0xc88662),WheatField.Noise(j,922)*.65f);
                masonry.Quad(Mouth(a,.337f,.220f,-.505f),Mouth(b,.337f,.220f,-.505f),
                    Mouth(b,.479f,.343f,-.505f),Mouth(a,.479f,.343f,-.505f),tone);
            }
            ColoredMesh(oven,"Brick masonry and barrel vault",masonry);
            foreach (float side in new[] {-1f,1f})
            {
                Box(oven,"Oven mouth jamb below arch",new Vector3(side*.421f,.713f,-.488f),
                    new Vector3(.136f,.15f,.052f),brick);
                Box(oven,"Stone shelf end",new Vector3(side*.571f,.609f,-.515f),new Vector3(.223f,.079f,.084f),stone);
            }
            var door=new MeshDraft();
            const float doorFace=-.531f;
            door.Quad(new Vector3(-.337f,.648f,doorFace),new Vector3(.337f,.648f,doorFace),
                new Vector3(.337f,.796f,doorFace),new Vector3(-.337f,.796f,doorFace),forged);
            for (int i=0; i<17; i++)
            {
                float a=i*Mathf.PI/17f,b=(i+1)*Mathf.PI/17f;
                door.Triangle(new Vector3(0,.796f,doorFace),Mouth(a,.336f,.220f,doorFace),
                    Mouth(b,.336f,.220f,doorFace),forged);
                door.Quad(Mouth(a,.303f,.193f,doorFace-.004f),Mouth(b,.303f,.193f,doorFace-.004f),
                    Mouth(b,.333f,.218f,doorFace-.004f),Mouth(a,.333f,.218f,doorFace-.004f),worn);
            }
            ColoredMesh(oven,"Arched cast iron baking door",door);
            Box(oven,"Door bottom binding",new Vector3(0,.664f,-.537f),new Vector3(.65f,.033f,.021f),worn);
            foreach (float y in new[] {.707f,.812f})
                Box(oven,"Forged door hinge",new Vector3(-.273f,y,-.55f),new Vector3(.155f,.041f,.039f),worn);
            Box(oven,"Baking door handle",new Vector3(.11f,.799f,-.593f),new Vector3(.208f,.029f,.065f),worn);

            for (int course=0; course<4; course++)
                Box(oven,"Chimney brick course",new Vector3(.243f,1.162f+course*.102f,.209f),
                    new Vector3(.329f,.095f,.294f),Color.Lerp(brick,darkBrick,course*.11f));
            Box(oven,"Chimney neck cap",new Vector3(.243f,1.551f,.209f),new Vector3(.385f,.072f,.347f),brick);

            for (int i=0; i<6; i++)
            {
                int row=i<3?0:i<5?1:2, offset=i-(row==0?0:row==1?3:5);
                Vector3 center=new Vector3(.777f+row*.071f+offset*.140f,.081f+row*.123f,-.075f);
                Color bark=Hex(i%2==0?0x7d5539:0x90623e);
                Transform log=Primitive(PrimitiveType.Cylinder,oven,"Stacked firewood with bark",center,
                    new Vector3(.148f,.255f,.142f),bark).transform;
                log.localRotation=Quaternion.Euler(90f,0,i*3.1f);
                Vector3 end=center-log.localRotation*Vector3.up*.256f;
                Transform cut=Primitive(PrimitiveType.Cylinder,oven,"Pale cut end grain",end,
                    new Vector3(.124f,.004f,.118f),Hex(0xd0a376)).transform;
                cut.localRotation=Quaternion.Euler(90f,0,i*3.1f);
            }
            Action(oven,"Repair or light the oven",new Vector3(0,.845f,-.566f),
                new Vector3(.91f,.80f,.37f),FarmAction.Oven);
            ovenBoarding = BuildOvenBoarding(oven);
        }
    }
}
