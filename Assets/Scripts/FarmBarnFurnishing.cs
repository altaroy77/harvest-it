using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private void BuildBarnWheatBay(Transform barn,Vector3 position,Color frame,Color wood)
        {
            Transform bin = Group(barn,"Low reinforced bin for loose wheat",position);
            foreach (float z in new[] {-.58f,.58f})
                BuildingBox(bin,"Underfloor pallet runner",new Vector3(0,.039f,z),new Vector3(1.75f,.081f,.146f),
                    frame,BuildingFinish.BarnWood,true);
            for (int i = 0; i < 7; i++)
                BuildingBox(bin,"Removable oak bottom board",new Vector3((i-3)*.249f,.109f,-.027f),
                    new Vector3(.238f,.064f,1.48f),Color.Lerp(wood,frame,WheatField.Noise(i,1511)*.52f),BuildingFinish.BarnWood,true);

            for (int side = -1; side <= 1; side += 2)
            {
                foreach (float z in new[] {-.754f,.686f})
                    BuildingBox(bin,"Vertical corner cleat",new Vector3(side*.865f,.26f,z),
                        new Vector3(.102f,.45f,.114f),frame,BuildingFinish.BarnWood,true);
                for (int i = 0; i < 3; i++)
                {
                    float y = .186f+i*.093f;
                    BuildingBox(bin,"Slatted wheat bin side",new Vector3(side*.843f,y,-.031f),
                        new Vector3(.053f,.088f,1.48f),Color.Lerp(wood,frame,i*.14f),BuildingFinish.BarnWood,true);
                }
                foreach (float z in new[] {-.753f,.687f})
                    BarnFastener(bin,new Vector3(side*.865f,.374f,z+.061f),.015f);
            }
            for (int i = 0; i < 3; i++)
                BuildingBox(bin,"Back board of the wheat bin",new Vector3(0,.183f+i*.092f,-.756f),
                    new Vector3(1.68f,.088f,.061f),Color.Lerp(wood,frame,.10f+i*.14f),BuildingFinish.BarnWood,true);
            BuildingBox(bin,"Chamfered loading lip",new Vector3(0,.129f,.729f),
                new Vector3(1.61f,.041f,.076f),BarnRepairWood,BuildingFinish.BarnWood,true);
            BuildBarnBroom(barn,new Vector3(-10.48f,FarmPlan.BarnFloor,-2.36f));
        }

        private void BuildBarnBroom(Transform parent,Vector3 at)
        {
            Transform broom = Group(parent,"Hand-bound straw broom",at);
            broom.localRotation = Quaternion.Euler(6f,-24f,6f);
            var handle = new MeshDraft();
            handle.Tube(t=>new Vector3(-.004f+t*.025f,.24f+t*1.14f,.007f),
                t=>Vector2.one*Mathf.Lerp(.022f,.016f,t),Vector3.forward,9,10,BarnRepairWood);
            Paint(ColoredMesh(broom,"Polished ash broom handle",handle),Color.white,BuildingFinish.BarnWood,true);
            var straw = new MeshDraft();
            for (int i = 0; i < 104; i++)
            {
                float angle = i*2.399963f;
                float spread = Mathf.Sqrt((i+.5f)/104f);
                Vector3 tip = new Vector3(Mathf.Cos(angle)*spread*.132f,
                    .009f+WheatField.Noise(i,1519)*.026f,Mathf.Sin(angle)*spread*.047f);
                Color tint = Color.Lerp(Hex(0x80623f),Hex(0xb99d63),WheatField.Noise(i,1520));
                straw.Bicone(Vector3.Lerp(tip,Vector3.up*.235f,.58f),tip*.58f+Vector3.down*.14f,.0047f,tint);
            }
            Paint(ColoredMesh(broom,"Spread of individual broom reeds",straw),Color.white,BuildingFinish.BarnCloth,true);
            for (int i = 0; i < 2; i++)
                Primitive(PrimitiveType.Cylinder,broom,"Wrapped hemp band",new Vector3(0,.196f+i*.028f,0),
                    new Vector3(.076f,.010f,.063f),Hex(0x6d5943));
        }

        private void BuildBarnStockRack(Transform rack,Color frame,Color wood)
        {
            foreach (float x in new[] {-1.43f,1.35f})
            foreach (float z in new[] {-.35f,.348f})
            {
                BuildingBox(rack,"Mortised oak rack upright",new Vector3(x,.624f,z),
                    new Vector3(.094f,1.24f,.096f),frame,BuildingFinish.BarnWood,true);
                BarnFastener(rack,new Vector3(x,.552f,z+.05f),.013f);
            }
            for (int row = 0; row < 2; row++)
            for (int i = 0; i < 4; i++)
                BuildingBox(rack,row == 0 ? "Low rack board" : "Shipment shelf board",
                    new Vector3(-.04f,row == 0 ? .144f : .557f,(i-1.5f)*.181f),
                    new Vector3(2.84f,.063f,.176f),Color.Lerp(wood,frame,(i+row)*.11f),BuildingFinish.BarnWood,true);
            foreach (float y in new[] {.124f,.555f})
                BuildingBox(rack,"Worn rack apron",new Vector3(-.04f,y,.373f),
                    new Vector3(2.83f,.120f,.047f),frame,BuildingFinish.BarnWood);
            BarnBeam(rack,"Cross brace behind the shipping rack",new Vector3(-1.39f,.20f,-.36f),
                new Vector3(1.33f,1.036f,-.36f),.051f,BarnOldWood);
            BuildSmallBarnCrate(rack,new Vector3(-.77f,.18f,-.03f),.64f,.47f,.27f);
            BuildSmallBarnCrate(rack,new Vector3(.33f,.18f,.072f),.67f,.46f,.28f);
        }

        private void BuildBarnPackingCorner(Transform barn)
        {
            Transform bench = Group(barn,"Old weighing and packing bench",new Vector3(2.60f,FarmPlan.BarnFloor,-2.57f));
            bench.localRotation = Quaternion.Euler(0,-90f,0);
            BuildWeighingTable(bench);
            foreach (float x in new[] {-1.18f,1.18f})
            {
                BarnBeam(bench,"Diagonal shelf bracket",new Vector3(x,1.26f,-.493f),new Vector3(x,1.64f,-.084f),.062f,BarnOldWood);
            }
            for (int i = 0; i < 4; i++)
                BuildingBox(bench,"Fixed shelf above the balance",new Vector3(0,1.66f,-.452f+i*.128f),
                    new Vector3(2.53f,.061f,.123f),BarnTimber,BuildingFinish.BarnWood,true);
            BuildBarnBasket(bench,new Vector3(-.81f,1.69f,-.114f));
            BuildSmallBarnCrate(bench,new Vector3(.82f,1.69f,-.096f),.61f,.35f,.18f);
            BuildSmallBarnCrate(bench,new Vector3(.71f,.018f,.061f),.83f,.62f,.34f);
            BuildSmallBarnCrate(bench,new Vector3(.73f,.357f,.032f),.70f,.57f,.24f);
            BuildPackingSkid(bench,new Vector3(-.69f,.003f,.025f));

            BuildBarnBalance(bench,new Vector3(-.54f,1.017f,.045f));
            BuildMeasuringTub(bench,new Vector3(.41f,1.017f,.11f));
            var paper = Group(bench,"Folded packing slips and worn pencil",new Vector3(1.004f,1.017f,.07f));
            paper.localRotation = Quaternion.Euler(0,12f,0);
            for (int i = 0; i < 5; i++)
                Box(paper,"Old order paper",new Vector3(i*.004f,.0035f+i*.0032f,-i*.004f),
                    new Vector3(.229f-i*.006f,.004f,.171f),Color.Lerp(Hex(0xbfa77d),Hex(0xdac6a0),i*.19f));
            var writing = new MeshDraft();
            for (int i = 0; i < 5; i++)
            {
                float z = -.047f+i*.021f;
                writing.Quad(new Vector3(-.077f,.0205f,z),new Vector3(-.077f,.0205f,z+.0017f),
                    new Vector3(.072f-i*.004f,.0205f,z+.0017f),new Vector3(.072f-i*.004f,.0205f,z),Hex(0x6f6558));
            }
            ColoredMesh(paper,"Faded ruled lines on shipping paper",writing);
            BarnBeam(paper,"Blunt joiner's pencil",new Vector3(-.085f,.029f,.075f),new Vector3(.073f,.029f,-.064f),
                .013f,Hex(0x95584a));
        }

        private void BuildPackingSkid(Transform bench,Vector3 position)
        {
            Transform pallet = Group(bench,"Repaired low sorting pallet",position);
            pallet.localRotation = Quaternion.Euler(0,4f,0);
            foreach (float x in new[] {-.405f,0f,.405f})
                ShapedBarnTimber(pallet,"Braced solid pallet runner",new Vector3(x,.033f,0),
                    new Vector3(.077f,.074f,.573f),BarnOldWood,BuildingFinish.BarnWood,edgeWear:.45f);
            for (int slat=0;slat<5;slat++)
            {
                float z = (slat-2f)*.108f;
                ShapedBarnTimber(pallet,slat==3 ? "Paler replacement pallet slat" : "Rough-sawn pallet slat",
                    new Vector3((slat%2==0?-.006f:.008f),.087f,z),new Vector3(.929f,.040f,.091f),
                    slat==3?BarnRepairWood:BarnTimber,BuildingFinish.BarnWood,edgeWear:.33f);
            }
            BuildSmallBarnCrate(pallet,new Vector3(-.126f,.107f,.015f),.389f,.423f,.236f);
        }

        private void BuildBarnBalance(Transform parent,Vector3 at)
        {
            Transform scale = Group(parent,"Cast-iron beam balance and brass scoop",at);
            scale.localRotation = Quaternion.Euler(0f,-9f,0f);
            Color iron = Hex(0x57534a), brass = Hex(0x9d8159);
            BarnTurnedMetal(scale,"Cast foot and turned fulcrum post",new[] {
                new Vector2(.003f,.01f),new Vector2(.003f,.145f),new Vector2(.026f,.161f),
                new Vector2(.039f,.139f),new Vector2(.049f,.059f),new Vector2(.088f,.036f),
                new Vector2(.222f,.029f),new Vector2(.250f,.043f),new Vector2(.256f,.018f)
            },iron,BuildingFinish.BarnIron);
            BuildingBox(scale,"Graduated brass lever",new Vector3(-.033f,.251f,0),
                new Vector3(.656f,.046f,.029f),brass,BuildingFinish.BarnBrass);
            for (int mark = 0; mark < 12; mark++)
                Box(scale,"Fine engraved graduation",new Vector3(-.215f+mark*.028f,.251f,.0156f),
                    new Vector3(.0019f,mark%3==0?.022f:.011f,.0028f),Hex(0x5d5648));
            BuildingBox(scale,"Sliding balance poise",new Vector3(.105f,.226f,0),
                new Vector3(.080f,.080f,.081f),iron,BuildingFinish.BarnIron);
            BarnFastener(scale,new Vector3(0,.254f,.023f),.021f);
            foreach (int side in new[] {-1,1})
            {
                float x = side < 0 ? -.38f : .31f;
                float bowlRadius = side < 0 ? .161f : .104f;
                Transform pan = Group(scale,side < 0 ? "Hollow brass scoop" : "Iron weight plate",new Vector3(x,.047f,0));
                BarnTurnedMetal(pan,"Thin turned pan with raised lip",new[] {
                    new Vector2(.000f,.009f),new Vector2(.006f,bowlRadius*.46f),
                    new Vector2(.018f,bowlRadius*.82f),new Vector2(.045f,bowlRadius),
                    new Vector2(.053f,bowlRadius-.006f),new Vector2(.019f,bowlRadius*.64f),
                    new Vector2(.015f,.009f)
                },side < 0 ? Hex(0xbda577) : iron,side < 0 ? BuildingFinish.BarnBrass : BuildingFinish.BarnIron);
                foreach (float rotation in new[] {30f,150f,270f})
                {
                    Vector3 pin = Quaternion.Euler(0,rotation,0)*Vector3.forward*(bowlRadius-.017f);
                    BarnBeam(scale,"Thin pan suspension",pan.localPosition+pin+Vector3.up*.046f,
                        new Vector3(x,.241f,0),.007f,brass,BuildingFinish.BarnIron);
                }
            }
            foreach (float x in new[] {.295f,.467f,.531f})
            {
                bool onPan = x < .33f;
                float size = onPan ? .061f : .053f-(x-.45f)*.21f;
                float center = (onPan ? .067f : 0f) + size*.48f;
                Primitive(PrimitiveType.Cylinder,scale,"Cast calibration weight",new Vector3(x,center,.026f),
                    new Vector3(size*1.15f,size*.48f,size*1.15f),iron);
                Primitive(PrimitiveType.Cylinder,scale,"Raised knob on the weight",new Vector3(x,center+size*.51f,.026f),
                    new Vector3(size*.48f,size*.18f,size*.48f),brass);
            }
        }

        private Transform BarnTurnedMetal(Transform parent,string name,Vector2[] profile,Color tint,BuildingFinish finish)
        {
            const int segments = 36;
            var vertices = new Vector3[profile.Length*segments];
            var triangles = new int[vertices.Length*6];
            for (int ring = 0, index = 0; ring < profile.Length; ring++)
            for (int side = 0; side < segments; side++)
            {
                float angle = side*2f*Mathf.PI/segments;
                Vector2 v = profile[ring];
                int next = (side+1)%segments, above = (ring+1)%profile.Length*segments, at = ring*segments;
                vertices[at+side] = new Vector3(Mathf.Cos(angle)*v.y,v.x,Mathf.Sin(angle)*v.y);
                triangles[index++] = at+side;
                triangles[index++] = above+side;
                triangles[index++] = above+next;
                triangles[index++] = at+side;
                triangles[index++] = above+next;
                triangles[index++] = at+next;
            }
            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            Transform bowl = Group(parent,name,Vector3.zero);
            bowl.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            bowl.gameObject.AddComponent<MeshRenderer>();
            Paint(bowl,tint,finish);
            return bowl;
        }

        private void BuildBarnBasket(Transform parent,Vector3 at)
        {
            Transform basket = Group(parent,"Shallow willow basket on the packing shelf",at);
            var weave = new MeshDraft();
            Color willow = Hex(0xa2865c), dry = Hex(0xbf9e6d);
            const int stakes = 34;
            for (int i = 0; i < stakes; i++)
            {
                float angle = i*2f*Mathf.PI/stakes;
                weave.Tube(t=>new Vector3(Mathf.Cos(angle)*(.19f+.051f*t),.013f+.198f*t,
                    Mathf.Sin(angle)*(.119f+.040f*t)),t=>Vector2.one*.0038f,Vector3.forward,3,6,willow);
            }
            for (int row = 0; row < 17; row++)
            {
                float h = row/16f;
                weave.Tube(t=>
                {
                    float angle = t*2f*Mathf.PI;
                    float crossing = Mathf.Cos(angle*stakes*.5f+row*Mathf.PI)*.0042f;
                    return new Vector3(Mathf.Cos(angle)*(.19f+.051f*h+crossing),.015f+.195f*h,
                        Mathf.Sin(angle)*(.119f+.04f*h+crossing));
                },t=>Vector2.one*(row==16 ? .009f : .0065f),Vector3.up,102,6,
                    Color.Lerp(willow,dry,WheatField.Noise(row,1536)*.8f),true);
            }
            Paint(ColoredMesh(basket,"Alternating willow weave and rounded rim",weave),Color.white,BuildingFinish.BarnWood,true);
            Primitive(PrimitiveType.Cylinder,basket,"Shallow plaited basket bottom",Vector3.up*.016f,
                new Vector3(.381f,.013f,.234f),willow);
        }

        private void BuildMeasuringTub(Transform bench,Vector3 at)
        {
            Transform tub = Group(bench,"Old wooden grain measure",at);
            var boards = new MeshDraft();
            boards.TurnedProfile(new[] {
                new Vector2(0f,.011f),new Vector2(0f,.112f),new Vector2(.214f,.137f),
                new Vector2(.214f,.118f),new Vector2(.032f,.097f),new Vector2(.033f,.012f)
            },Vector3.up,26,BarnBoards);
            Paint(ColoredMesh(tub,"Hollow measure with visible end grain",boards),Color.white,BuildingFinish.BarnWood,true);
            var iron = new MeshDraft();
            iron.TurnedProfile(new[] {
                new Vector2(.156f,.130f),new Vector2(.156f,.137f),new Vector2(.178f,.139f),new Vector2(.178f,.131f)
            },Vector3.up,27,Hex(0x62584a));
            for (int side = -1; side <= 1; side += 2)
                iron.Tube(t=>new Vector3(side*(.127f+.043f*Mathf.Sin(t*Mathf.PI)),.146f+(t-.5f)*.082f,0f),
                    t=>Vector2.one*.009f,Vector3.forward,12,8,Hex(0x62584a));
            Paint(ColoredMesh(tub,"Hoop and forged side grips",iron),Color.white,BuildingFinish.BarnIron,true);
        }

        private void BuildSmallBarnCrate(Transform parent,Vector3 at,float width,float depth,float height)
        {
            Transform crate = Group(parent,"Open slatted box with nailed cleats",at);
            crate.localRotation = Quaternion.Euler(0,at.x > 0f ? 3f : -5f,0);
            for (int i = 0; i < 4; i++)
                BuildingBox(crate,"Crate bottom slat",new Vector3((i-1.5f)*width/4,.021f,0),
                    new Vector3(width*.241f,.041f,depth),BarnTimber,BuildingFinish.BarnWood);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = 0; row < 2; row++)
                {
                    float y = (row+.5f)*height*.5f;
                    Color tone = Color.Lerp(BarnBoards,BarnTimber,row*.25f);
                    BuildingBox(crate,"End board with a narrow gap",new Vector3(0,y,side*(depth*.5f-.015f)),
                        new Vector3(width,height*.47f,.033f),tone,BuildingFinish.BarnWood);
                    BuildingBox(crate,"Side board with worn edge",new Vector3(side*(width*.5f-.015f),y,0),
                        new Vector3(.033f,height*.47f,depth-.068f),tone,BuildingFinish.BarnWood);
                    BarnFastener(crate,new Vector3(side*(width*.5f-.052f),y,depth*.5f+.002f),.011f);
                }
                foreach (float z in new[] {-1f,1f})
                    BuildingBox(crate,"Corner cleat",new Vector3(side*(width*.5f-.043f),height*.52f,z*(depth*.5f-.038f)),
                        new Vector3(.047f,height*1.04f,.045f),BarnOldWood,BuildingFinish.BarnWood);
            }
        }

        private void BarnFastener(Transform parent,Vector3 at,float size)
        {
            Transform head = Primitive(PrimitiveType.Cylinder,parent,"Round oxidised hand-set fastener",at,
                new Vector3(size*2f,.0047f,size*2f),BarnIron).transform;
            head.localRotation = Quaternion.Euler(90f,0f,0f);
            Paint(head,Hex(0x656052),BuildingFinish.BarnIron);
        }
    }
}
