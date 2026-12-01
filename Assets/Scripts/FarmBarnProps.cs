using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private void DressBarnFamilyStorage(Transform barn)
        {
            float floor = FarmPlan.BarnFloor;
            BuildGrainBarrel(barn,new Vector3(-9.83f,floor,-7.76f));

            Transform sacks = Group(barn,"Burlap grain sacks by the barrel",new Vector3(-8.98f,floor,-8.22f));
            var sack = new MeshDraft();
            sack.TurnedProfile(new[] {
                new Vector2(.01f,.025f),new Vector2(.025f,.24f),new Vector2(.113f,.272f),
                new Vector2(.305f,.242f),new Vector2(.425f,.169f),new Vector2(.47f,.069f),
                new Vector2(.51f,.057f),new Vector2(.542f,.106f),new Vector2(.54f,.029f)
            },Vector3.up,22,Hex(0xbfa783));
            Transform first = ColoredMesh(sacks,"Slumped burlap sack",sack);
            Paint(first,Color.white,BuildingFinish.BarnCloth,true);
            first.localRotation = Quaternion.Euler(12f,-17f,-13f);
            var tie = new MeshDraft();
            tie.Tube(t=>new Vector3(.072f*Mathf.Cos(t*2f*Mathf.PI),.468f+.012f*t,.072f*Mathf.Sin(t*2f*Mathf.PI)),
                t=>Vector2.one*.009f,Vector3.up,24,7,Hex(0x877153));
            Paint(ColoredMesh(first,"Tied mouth of the grain sack",tie),Color.white,BuildingFinish.BarnCloth,true);
            Transform folded = Group(sacks,"Folded spare sack",new Vector3(.285f,.006f,.295f));
            folded.localRotation = Quaternion.Euler(0f,-21f,0f);
            for (int layer = 0; layer < 3; layer++)
                BuildingBox(folded,"Folded fabric layer",new Vector3(layer*.012f,layer*.027f+.018f,layer*.011f),
                    new Vector3(.48f-layer*.023f,.033f,.39f-layer*.025f),
                    Color.Lerp(Hex(0xae9570),Hex(0xc5ad87),layer*.27f),BuildingFinish.BarnCloth);
            BuildingBox(folded,"Faded blue seam on spare sack",new Vector3(-.117f,.093f,.028f),
                new Vector3(.029f,.005f,.318f),Hex(0x767f74),BuildingFinish.BarnCloth);

            Transform rack = Group(barn,"Old tool rack under the loft",new Vector3(-7.67f,floor+1.79f,-8.87f));
            BuildingBox(rack,"Reused tool board",Vector3.zero,new Vector3(2.24f,.218f,.081f),
                BarnOldWood,BuildingFinish.BarnWood);
            foreach (float x in new[] {-.92f,-.41f,.15f,.78f})
                BarnBeam(rack,"Tool peg",new Vector3(x,.027f,.027f),new Vector3(x,.057f,.17f),.037f,BarnRepairWood);

            var spade = Group(rack,"Old flat grain shovel",new Vector3(-.84f,-.05f,.148f));
            spade.localRotation = Quaternion.Euler(4f,11f,-8f);
            var handle = new MeshDraft();
            handle.Tube(t=>new Vector3(0,-.96f+t*1.14f,0),t=>Vector2.one*Mathf.Lerp(.022f,.028f,t),
                Vector3.forward,9,10,BarnRepairWood);
            handle.Tube(t=>new Vector3(.088f*Mathf.Cos(Mathf.PI*t),.046f+.118f*Mathf.Sin(Mathf.PI*t),0f),
                t=>Vector2.one*.025f,Vector3.forward,12,8,BarnBoards);
            Paint(ColoredMesh(spade,"Ash shaft and rounded grip",handle),Color.white,BuildingFinish.BarnWood,true);
            var blade = new MeshDraft();
            blade.Quad(new Vector3(-.118f,-1.23f,.031f),new Vector3(.118f,-1.23f,.031f),
                new Vector3(.154f,-.943f,.003f),new Vector3(-.154f,-.943f,.003f),BarnIron);
            blade.Quad(new Vector3(-.135f,-1.229f,.081f),new Vector3(-.118f,-1.23f,.031f),
                new Vector3(-.154f,-.943f,.003f),new Vector3(-.159f,-.949f,.064f),Hex(0x665c4d));
            blade.Quad(new Vector3(.118f,-1.23f,.031f),new Vector3(.135f,-1.229f,.081f),
                new Vector3(.159f,-.949f,.064f),new Vector3(.154f,-.943f,.003f),Hex(0x665c4d));
            Paint(ColoredMesh(spade,"Bent and worn iron scoop blade",blade),Color.white,BuildingFinish.BarnIron,true);

            AddBarnCoiledRope(rack,new Vector3(-.23f,-.305f,.174f));
            var hook = new MeshDraft();
            hook.Tube(t=>new Vector3(.188f+.078f*Mathf.Cos((.14f+t*.72f)*2f*Mathf.PI),
                -.24f-.091f*Mathf.Sin((.14f+t*.72f)*2f*Mathf.PI),.055f),
                t=>new Vector2(.019f,.012f),Vector3.forward,20,7,Hex(0x5e574c));
            Paint(ColoredMesh(rack,"Old horseshoe on the peg rail",hook),Color.white,BuildingFinish.BarnIron,true);

            Transform scoop = Group(rack,"Wooden grain scoop",new Vector3(.79f,-.26f,.165f));
            scoop.localRotation = Quaternion.Euler(12f,-13f,14f);
            BarnBeam(scoop,"Scoop handle",new Vector3(0,.154f,0),new Vector3(0,-.13f,0),.038f,BarnOldWood);
            var bowl = new MeshDraft();
            bowl.TurnedProfile(new[] {
                new Vector2(-.165f,.04f),new Vector2(-.22f,.13f),new Vector2(-.339f,.183f),
                new Vector2(-.355f,.159f),new Vector2(-.254f,.123f),new Vector2(-.218f,.046f)
            },Vector3.up,23,BarnBoards);
            Paint(ColoredMesh(scoop,"Hollow carved grain bowl",bowl),Color.white,BuildingFinish.BarnWood,true);

            var stems = new MeshDraft();
            for (int i = 0; i < 145; i++)
            {
                float t = WheatField.Noise(i,1282);
                float x = Mathf.Lerp(-9.25f,-6.8f,t);
                float z = -8.67f + WheatField.Noise(i,1283)*(.37f + t*.6f);
                Vector3 point = new Vector3(x,.086f + WheatField.Noise(i,1284)*.009f,z);
                stems.Bicone(point,new Vector3(.066f,.001f,(WheatField.Noise(i,1285)-.5f)*.18f),
                    .0027f,Color.Lerp(Hex(0xae8b52),Hex(0xd0ab6d),WheatField.Noise(i,1286)));
            }
            ColoredMesh(barn,"Dry stalks swept against the back wall",stems);
        }

        private void BuildGrainBarrel(Transform barn,Vector3 at)
        {
            Transform barrel = Group(barn,"Coopered grain barrel with worn hoops",at);
            var staves = new MeshDraft();
            float[] heights = {.025f,.143f,.397f,.659f,.784f};
            float[] radii = {.294f,.328f,.361f,.332f,.300f};
            const int count = 19;
            for (int i = 0; i < count; i++)
            {
                float first = (i+.018f)*2f*Mathf.PI/count;
                float last = (i+.982f)*2f*Mathf.PI/count;
                Color tone = Color.Lerp(BarnOldWood,BarnRepairWood,WheatField.Noise(i,1291)*.84f);
                for (int j = 0; j < heights.Length-1; j++)
                {
                    Vector3 a = new Vector3(Mathf.Cos(first)*radii[j],heights[j],Mathf.Sin(first)*radii[j]);
                    Vector3 b = new Vector3(Mathf.Cos(last)*radii[j],heights[j],Mathf.Sin(last)*radii[j]);
                    Vector3 c = new Vector3(Mathf.Cos(last)*radii[j+1],heights[j+1],Mathf.Sin(last)*radii[j+1]);
                    Vector3 d = new Vector3(Mathf.Cos(first)*radii[j+1],heights[j+1],Mathf.Sin(first)*radii[j+1]);
                    staves.Quad(a,d,c,b,tone);
                }
            }
            Paint(ColoredMesh(barrel,"Shaped oak staves and narrow seams",staves),Color.white,BuildingFinish.BarnWood,true);
            var rings = new MeshDraft();
            foreach (var rim in new[] {(.122f,.330f),(.296f,.354f),(.593f,.346f),(.733f,.318f)})
            {
                float y = rim.Item1, radius = rim.Item2;
                rings.TurnedProfile(new[] {
                    new Vector2(y-.019f,radius-.014f),new Vector2(y-.019f,radius+.009f),
                    new Vector2(y+.020f,radius+.009f),new Vector2(y+.020f,radius-.014f)
                },Vector3.up,32,Hex(0x59554a));
            }
            Paint(ColoredMesh(barrel,"Riveted iron barrel hoops",rings),Color.white,BuildingFinish.BarnIron,true);
            Transform lid = Primitive(PrimitiveType.Cylinder,barrel,"Recessed timber lid",Vector3.up*.759f,
                new Vector3(.591f,.022f,.591f),BarnBoards).transform;
            Paint(lid,BarnBoards,BuildingFinish.BarnWood);
            BuildingBox(barrel,"Lid hand cleat",new Vector3(.014f,.799f,.037f),
                new Vector3(.267f,.053f,.085f),BarnOldWood,BuildingFinish.BarnWood);
            BoxCollider shape = barrel.gameObject.AddComponent<BoxCollider>();
            shape.center = Vector3.up*.396f;
            shape.size = new Vector3(.65f,.792f,.65f);
        }

        private void AddBarnCoiledRope(Transform parent,Vector3 at)
        {
            var rope = new MeshDraft();
            for (int coil = 0; coil < 4; coil++)
            {
                int turn = coil;
                rope.Tube(t =>
                {
                    float angle = t*2f*Mathf.PI;
                    float radius = .131f + turn*.022f;
                    return at + new Vector3(Mathf.Cos(angle)*radius+.012f*turn,
                        Mathf.Sin(angle)*radius*1.43f,.004f+turn*.018f+.009f*Mathf.Sin(3f*angle+turn));
                },t=>Vector2.one*.014f,Vector3.forward,30,7,
                    Color.Lerp(Hex(0xaa8f64),Hex(0x7d694d),turn*.15f),true);
            }
            rope.Tube(t=>at+new Vector3(.12f-.085f*t,.136f-.45f*t,.057f+.041f*Mathf.Sin(t*Mathf.PI)),
                t=>Vector2.one*.013f,Vector3.forward,13,7,Hex(0x9b8054));
            Paint(ColoredMesh(parent,"Hemp rope hanging from worn pegs",rope),Color.white,BuildingFinish.BarnCloth,true);
        }

        private void DressDavidCorner(Transform loft,Transform seat)
        {
            Transform chest = Group(loft,"David's old family chest",new Vector3(-8.50f,0,-8.41f));
            chest.localRotation = Quaternion.Euler(0f,-9f,0f);
            Color caseWood = Hex(0x826347), old = Hex(0x4f4b47);
            BuildingBox(chest,"Joined wooden chest",new Vector3(0,.204f,0),new Vector3(.90f,.37f,.51f),
                caseWood,BuildingFinish.BarnWood,true);
            BuildingBox(chest,"Overhanging chest lid",new Vector3(0,.402f,0),new Vector3(.94f,.065f,.55f),
                BarnBoards,BuildingFinish.BarnWood);
            foreach (float x in new[] {-.359f,.359f})
            {
                BuildingBox(chest,"Worn chest runners",new Vector3(x,.034f,0),
                    new Vector3(.10f,.069f,.50f),BarnOldWood,BuildingFinish.BarnWood);
                BuildingBox(chest,"Forged strapping over the lid",new Vector3(x,.440f,.005f),
                    new Vector3(.079f,.014f,.546f),old,BuildingFinish.BarnIron);
                BuildingBox(chest,"Front chest strap",new Vector3(x,.365f,.259f),
                    new Vector3(.079f,.155f,.015f),old,BuildingFinish.BarnIron);
                Box(chest,"Strap rivet",new Vector3(x,.337f,.272f),new Vector3(.023f,.024f,.014f),Hex(0x9a8160));
            }
            BuildingBox(chest,"Chest latch and plate",new Vector3(.01f,.322f,.266f),
                new Vector3(.106f,.111f,.024f),old,BuildingFinish.BarnIron);
            Box(chest,"Dark keyhole",new Vector3(.01f,.313f,.281f),new Vector3(.019f,.032f,.009f),Hex(0x2d2926));

            BuildBarnLantern(chest,new Vector3(.233f,.445f,.03f));
            var fabric = new MeshDraft();
            const int tilesX = 12, tilesZ = 18;
            Vector3 Fold(int x,int z)
            {
                float u = x/(float)tilesX, v = z/(float)tilesZ;
                float drop = Mathf.InverseLerp(.75f,1f,u);
                float edge = Mathf.Lerp(-.134f,.303f,Mathf.Clamp01(u/.75f));
                float wrinkle = .006f*Mathf.Sin(u*21f+v*2.7f) + .007f*Mathf.Sin(v*21f);
                return new Vector3(edge+.033f*Mathf.Sin(drop*Mathf.PI*.5f),.552f+wrinkle-drop*.209f,-.43f+v*.49f);
            }
            for (int x = 0; x < tilesX; x++)
            for (int z = 0; z < tilesZ; z++)
            {
                float plaid = (x%5==1 ? .34f : 0f) + (z%6==2 ? .35f : 0f);
                Color tint = Color.Lerp(Hex(0x687372),Hex(0xbba684),plaid);
                fabric.Quad(Fold(x,z),Fold(x,z+1),Fold(x+1,z+1),Fold(x+1,z),tint);
            }
            Paint(ColoredMesh(seat,"Faded woven cloth draped over the bench",fabric),Color.white,BuildingFinish.BarnCloth,true);
        }

        private void BuildBarnLantern(Transform parent,Vector3 at)
        {
            Transform lantern = Group(parent,"David's old oil lantern",at);
            lantern.localRotation = Quaternion.Euler(0f,14f,0f);
            var metal = new MeshDraft();
            Color tin = Hex(0x676151);
            metal.TurnedProfile(new[] {
                new Vector2(.007f,.092f),new Vector2(.014f,.103f),new Vector2(.064f,.103f),
                new Vector2(.086f,.073f),new Vector2(.108f,.070f),new Vector2(.11f,.016f),
                new Vector2(.004f,.016f)
            },Vector3.up,25,tin);
            metal.TurnedProfile(new[] {
                new Vector2(.232f,.068f),new Vector2(.256f,.068f),new Vector2(.269f,.091f),
                new Vector2(.282f,.061f),new Vector2(.319f,.043f),new Vector2(.328f,.021f),
                new Vector2(.271f,.018f),new Vector2(.238f,.040f)
            },Vector3.up,25,tin);
            foreach (int side in new[] {-1,1})
                metal.Tube(t=>new Vector3(side*(.079f+.029f*Mathf.Sin(Mathf.PI*t)),.053f+.226f*t,0f),
                    t=>Vector2.one*.011f,Vector3.forward,14,8,tin);
            metal.Tube(t=>new Vector3(.109f*Mathf.Cos(Mathf.PI*t),.263f+.146f*Mathf.Sin(Mathf.PI*t),0f),
                t=>Vector2.one*.006f,Vector3.forward,23,7,Hex(0x56514b));
            Paint(ColoredMesh(lantern,"Patinated oil reservoir, cap and bail",metal),Color.white,BuildingFinish.BarnIron,true);

            var globe = new MeshDraft();
            globe.TurnedProfile(new[] {
                new Vector2(.105f,.058f),new Vector2(.131f,.070f),new Vector2(.181f,.074f),
                new Vector2(.225f,.061f),new Vector2(.242f,.052f),new Vector2(.242f,.033f),
                new Vector2(.105f,.033f)
            },Vector3.up,25,Hex(0xb29b67));
            Transform glass = ColoredMesh(lantern,"Sooted amber lantern globe",globe);
            MeshRenderer glassRenderer = glass.GetComponent<MeshRenderer>();
            glassRenderer.sharedMaterial = new Material(Resources.Load<Shader>("BarnLanternGlass"));
            glassRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Primitive(PrimitiveType.Cylinder,lantern,"Dark wick shoe",Vector3.up*.121f,
                new Vector3(.047f,.024f,.047f),Hex(0x51463a));
            Transform burner = Primitive(PrimitiveType.Cylinder,lantern,"Brass wick adjuster",new Vector3(0,.085f,.104f),
                new Vector3(.044f,.017f,.044f),Hex(0x8c7550)).transform;
            burner.localRotation = Quaternion.Euler(90f,0f,0f);
        }
    }
}
