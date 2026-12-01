using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private void BuildBarnHayfork(Transform loft,Vector3 at)
        {
            Transform fork = Group(loft,"Hayfork with curved iron tines",at);
            fork.localRotation = Quaternion.Euler(-8f,14f,-6f);
            var shaft = new MeshDraft();
            shaft.Tube(t=>new Vector3(.014f*Mathf.Sin(t*2.7f),.402f+1.23f*t,.006f*t),
                t=>Vector2.one*Mathf.Lerp(.022f,.016f,t),Vector3.forward,16,12,BarnRepairWood);
            Paint(ColoredMesh(fork,"Worn oval ash shaft",shaft),Color.white,BuildingFinish.BarnWood,true);
            Color iron = Hex(0x5d5c51);
            var head = new MeshDraft();
            head.TurnedProfile(new[] {
                new Vector2(.307f,.015f),new Vector2(.341f,.033f),new Vector2(.439f,.029f),
                new Vector2(.456f,.024f),new Vector2(.439f,.021f),new Vector2(.307f,.012f)
            },Vector3.up,16,iron);
            head.Tube(t=>new Vector3(Mathf.Lerp(-.194f,.194f,t),.305f+.049f*Mathf.Sin(t*Mathf.PI),.007f),
                t=>new Vector2(.016f,.020f),Vector3.up,18,8,iron);
            for (int i = 0; i < 4; i++)
            {
                float x = (i-1.5f)*.116f;
                head.Tube(t=>new Vector3(x*(1f+.08f*t),Mathf.Lerp(.323f,.026f,t),.012f+.110f*t*t),
                    t=>new Vector2(Mathf.Lerp(.014f,.0017f,t*t),Mathf.Lerp(.011f,.0016f,t*t)),
                    Vector3.right,12,8,Color.Lerp(iron,Hex(0x807460),i*.13f));
            }
            Paint(ColoredMesh(fork,"Socket and four tapered forged tines",head),Color.white,BuildingFinish.BarnIron,true);
            BarnFastener(fork,new Vector3(0,.413f,.030f),.0105f);
        }

        private void BuildBarnHoist(Transform barn,Vector3 at)
        {
            Transform block = Group(barn,"Old timber hay hoist with a grooved sheave",at);
            Color iron = Hex(0x5a554a), hemp = Hex(0xa38860);
            BuildingBox(block,"Hoist hanger joined to the tie beam",new Vector3(0,.026f,-.187f),
                new Vector3(.186f,.149f,.40f),BarnTimber,BuildingFinish.BarnWood);
            var wheel = new MeshDraft();
            wheel.TurnedProfile(new[] {
                new Vector2(-.050f,.022f),new Vector2(-.050f,.126f),new Vector2(-.026f,.126f),
                new Vector2(-.014f,.096f),new Vector2(.014f,.096f),new Vector2(.026f,.126f),
                new Vector2(.050f,.126f),new Vector2(.050f,.022f)
            },Vector3.forward,29,BarnRepairWood);
            Transform sheave = ColoredMesh(block,"Grooved hardwood pulley wheel",wheel);
            sheave.localPosition = Vector3.down*.24f;
            Paint(sheave,Color.white,BuildingFinish.BarnWood,true);
            foreach (float z in new[] {-.076f,.076f})
            {
                BuildingBox(block,"Weathered side of the hoist block",new Vector3(0,-.224f,z),
                    new Vector3(.138f,.298f,.042f),BarnOldWood,BuildingFinish.BarnWood);
                BuildingBox(block,"Rounded iron hanger strap",new Vector3(0,-.093f,z),
                    new Vector3(.052f,.213f,.026f),iron,BuildingFinish.BarnIron);
            }
            BarnFastener(block,new Vector3(0,-.246f,.105f),.034f);
            BarnFastener(block,new Vector3(0,-.033f,.10f),.027f);
            var rope = new MeshDraft();
            rope.Tube(t=>
            {
                if (t < .56f)
                {
                    float reach = t/.56f;
                    return new Vector3(-.106f-.027f*Mathf.Sin(reach*Mathf.PI),Mathf.Lerp(-2.20f,-.24f,reach),0f);
                }
                if (t < .73f)
                {
                    float angle = Mathf.PI*(1f-Mathf.InverseLerp(.56f,.73f,t));
                    return new Vector3(Mathf.Cos(angle)*.106f,-.24f+Mathf.Sin(angle)*.106f,0f);
                }
                float tail = Mathf.InverseLerp(.73f,1f,t);
                return new Vector3(.106f+tail*.06f,-.24f-tail*.72f,.044f*tail*tail);
            },t=>Vector2.one*.010f,Vector3.forward,81,8,hemp);
            Paint(ColoredMesh(block,"Hemp line seated in the pulley groove",rope),Color.white,BuildingFinish.BarnCloth,true);
        }

        private void DressBarnLoftStorage(Transform loft)
        {
            Transform timber = Group(loft,"Spare repair boards stacked under a harness",new Vector3(-6.19f,0,-8.51f));
            timber.localRotation = Quaternion.Euler(0f,4f,0f);
            foreach (float x in new[] {-.61f,.48f})
            {
                BuildingBox(timber,"Low timber support with worn edges",new Vector3(x,.122f,0),
                    new Vector3(.118f,.244f,.49f),BarnOldWood,BuildingFinish.BarnWood,true);
                BuildingBox(timber,"Upper cleat on the board support",new Vector3(x,.256f,0),
                    new Vector3(.128f,.045f,.51f),BarnTimber,BuildingFinish.BarnWood);
            }
            for (int i = 0; i < 7; i++)
            {
                float length = 1.48f+WheatField.Noise(i,1514)*.26f;
                Transform plank = BuildingBox(timber,"Salvaged plank with uneven length",
                    new Vector3((WheatField.Noise(i,1516)-.5f)*.16f,.294f+i*.049f,(i%3-1)*.059f),
                    new Vector3(length,.046f,.20f+WheatField.Noise(i,1517)*.12f),
                    Color.Lerp(BarnRepairWood,BarnOldWood,WheatField.Noise(i,1518)*.70f),BuildingFinish.BarnWood);
                plank.localRotation = Quaternion.Euler(0f,(WheatField.Noise(i,1515)-.5f)*6f,0f);
            }

            Transform harness = Group(loft,"Old leather horse collar hanging on the back wall",new Vector3(-6.25f,1.33f,-8.82f));
            BuildingBox(harness,"Oak plate behind the harness",new Vector3(0,.363f,-.042f),
                new Vector3(.311f,.166f,.054f),BarnOldWood,BuildingFinish.BarnWood);
            BarnBeam(harness,"Stout peg under the harness",new Vector3(0,.338f,-.031f),
                new Vector3(0,.366f,.159f),.057f,BarnRepairWood);
            var leather = new MeshDraft();
            leather.Tube(t=>
            {
                float angle = 2f*Mathf.PI*t;
                return new Vector3(Mathf.Cos(angle)*.243f*(1+.17f*Mathf.Sin(angle)),
                    Mathf.Sin(angle)*.323f,.058f+.02f*Mathf.Cos(angle));
            },t=>new Vector2(.036f,.049f),Vector3.forward,37,10,Hex(0x5d4939),true);
            Paint(ColoredMesh(harness,"Padded collar with shaded leather",leather),Color.white,BuildingFinish.BarnCloth,true);
            var stitching = new MeshDraft();
            for (int i = 0; i < 49; i++)
            {
                float angle = i*2f*Mathf.PI/49f;
                Vector3 stitch = new Vector3(Mathf.Cos(angle)*.243f*(1+.17f*Mathf.Sin(angle)),
                    Mathf.Sin(angle)*.323f,.094f+.02f*Mathf.Cos(angle));
                stitching.Bicone(stitch,new Vector3(-Mathf.Sin(angle),Mathf.Cos(angle),0f)*.0063f,
                    .0017f,Hex(0x9b7a56));
            }
            ColoredMesh(harness,"Worn saddle stitching on the collar",stitching);
            var strap = new MeshDraft();
            strap.Tube(t=>new Vector3(.055f+.026f*Mathf.Sin(3.2f*t),-.281f-.274f*t,.09f+.078f*t),
                t=>new Vector2(.021f,.005f),Vector3.forward,13,6,Hex(0x674f3e));
            Paint(ColoredMesh(harness,"Loose leather strap with a rolled edge",strap),Color.white,BuildingFinish.BarnCloth,true);
            var buckle = new MeshDraft();
            buckle.Tube(t=>
            {
                float angle = 2f*Mathf.PI*t;
                return new Vector3(.078f+Mathf.Cos(angle)*.026f,-.457f+Mathf.Sin(angle)*.036f,.145f);
            },t=>Vector2.one*.006f,Vector3.forward,17,7,Hex(0x827359),true);
            Paint(ColoredMesh(harness,"Bent brass buckle with a distinct outline",buckle),Color.white,BuildingFinish.BarnIron,true);

            Transform shelf = Group(loft,"Small oil and wick shelf beside David's seat",new Vector3(-9.45f,1.04f,-8.822f));
            BuildingBox(shelf,"Short wall shelf",Vector3.zero,new Vector3(.97f,.057f,.292f),
                BarnTimber,BuildingFinish.BarnWood,true);
            foreach (float x in new[] {-.36f,.36f})
                BarnBeam(shelf,"Old shelf bracket",new Vector3(x,-.25f,-.102f),new Vector3(x,-.03f,.105f),.056f,BarnOldWood);
            var tin = new MeshDraft();
            tin.TurnedProfile(new[] {
                new Vector2(.030f,.012f),new Vector2(.030f,.079f),new Vector2(.052f,.083f),
                new Vector2(.187f,.083f),new Vector2(.219f,.053f),new Vector2(.226f,.028f),
                new Vector2(.250f,.025f),new Vector2(.254f,.011f)
            },Vector3.up,22,Hex(0x778383));
            Transform can = ColoredMesh(shelf,"Soldered oil tin with a rolled seam",tin);
            can.localPosition = new Vector3(-.23f,0f,0f);
            Paint(can,Color.white,BuildingFinish.BarnIron,true);
            var lid = Primitive(PrimitiveType.Cylinder,can,"Screw cap with worn rim",Vector3.up*.252f,
                new Vector3(.058f,.016f,.058f),Hex(0x84775f)).transform;
            Paint(lid,Hex(0x837864),BuildingFinish.BarnIron);
            BuildSmallBarnCrate(shelf,new Vector3(.23f,.028f,-.005f),.31f,.22f,.13f);
            BarnBeam(shelf,"Spare cotton lamp wick",new Vector3(.17f,.169f,0),new Vector3(.32f,.157f,-.041f),
                .013f,Hex(0xd2c497),BuildingFinish.BarnCloth);
        }
    }
}
