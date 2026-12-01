using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private void JoinedWorktop(Transform table,Vector2 size,float height,float thickness,int courses,float endBoard,Color oak,int seed)
        {
            Transform top = Group(table,"Joined plank worktop",new Vector3(0,height-thickness*.5f,0));
            var contact = top.gameObject.AddComponent<BoxCollider>();
            contact.size = new Vector3(size.x,thickness,size.y);
            float pitch = size.y/courses;
            for (int i = 0; i < courses; i++)
            {
                float depth = -size.y*.5f+(i+.5f)*pitch;
                Color tone = Color.Lerp(oak,Hex(0x77583b),WheatField.Noise(i,seed)*.39f);
                ShapedBarnTimber(top,"Lengthwise worktop plank",new Vector3(0,0,depth),
                    new Vector3(size.x-2f*endBoard-.0035f,thickness,pitch-.0023f),tone,BuildingFinish.BarnWood,edgeWear:.38f);
            }
            foreach (float side in new[] {-1f,1f})
            {
                float x = side*(size.x-endBoard)*.5f;
                ShapedBarnTimber(top,"Cross-grain end board",new Vector3(x,0,0),
                    new Vector3(endBoard,thickness,size.y),Color.Lerp(oak,BarnOldWood,.16f),BuildingFinish.BarnWood,edgeWear:.54f);
                foreach (float z in new[] {-size.y*.31f,size.y*.31f})
                    TablePeg(top,new Vector3(x,thickness*.5f-.0013f,z),Vector3.up,.0087f);
            }
        }

        private void TableLegs(Transform table,float halfX,float halfZ,float height,Vector2 size,float taper,Color wood,bool solid = false)
        {
            foreach (float x in new[] {-halfX,halfX})
                foreach (float z in new[] {-halfZ,halfZ})
                    ShapedBarnTimber(table,"Fitted timber leg",new Vector3(x,height*.5f,z),
                        new Vector3(size.x,height,size.y),wood,BuildingFinish.BarnWood,solid,edgeWear:.57f,footTaper:taper);
        }

        private void TableEndRails(Transform table,float halfX,float span,float height,float band,Color wood)
        {
            foreach (float x in new[] {-halfX,halfX})
                ShapedBarnTimber(table,"Tenoned end rail",new Vector3(x,height,0),
                    new Vector3(.076f,band,span),wood,BuildingFinish.BarnWood,edgeWear:.55f);
        }

        private void TablePeg(Transform table,Vector3 position,Vector3 normal,float radius)
        {
            Transform peg = Primitive(PrimitiveType.Cylinder,table,"End of a drawbored hardwood peg",position,
                new Vector3(radius*2f,.003f,radius*2f),BarnOldWood).transform;
            peg.localRotation = Quaternion.FromToRotation(Vector3.up,normal);
            Paint(peg,Hex(0x604733),BuildingFinish.BarnWood,quietWoodGrain:true);
        }

        private void FittedTableDrawer(Transform table,Vector3 at,float width,float height,Color wood)
        {
            Transform drawer = Group(table,"Wooden drawer in its own opening",at);
            ShapedBarnTimber(drawer,"Inset drawer front",Vector3.zero,new Vector3(width,height,.044f),
                wood,BuildingFinish.BarnWood,edgeWear:.54f);
            foreach (float x in new[] {-width*.5f+.026f,width*.5f-.026f})
                ShapedBarnTimber(drawer,"Drawer side behind the face",new Vector3(x,.002f,-.175f),
                    new Vector3(.026f,height*.73f,.332f),BarnInnerBoard,BuildingFinish.BarnWood,edgeWear:.44f);
            ShapedBarnTimber(drawer,"Drawer bottom in the runners",new Vector3(0,-height*.34f,-.175f),
                new Vector3(width-.044f,.017f,.332f),BarnOldWood,BuildingFinish.BarnWood,edgeWear:.37f);
            Color iron = Hex(0x675c49);
            foreach (float x in new[] {-.065f,.065f})
            {
                Transform tab = Primitive(PrimitiveType.Cylinder,drawer,"Oval lug with a forged pin",new Vector3(x,.015f,.024f),
                    new Vector3(.039f,.006f,.049f),iron).transform;
                tab.localRotation = Quaternion.Euler(90f,0f,0f);
                Paint(tab,iron,BuildingFinish.BarnIron);
                BarnFastener(drawer,new Vector3(x,.022f,.032f),.0056f);
            }
            var grip = new MeshDraft();
            grip.Tube(t=>new Vector3((t-.5f)*.13f,.010f-.025f*Mathf.Sin(Mathf.PI*t),.031f+.027f*Mathf.Sin(Mathf.PI*t)),
                t=>new Vector2(.0053f,.0064f),Vector3.up,22,10,iron);
            Paint(ColoredMesh(drawer,"Hanging iron drawer pull",grip),Color.white,BuildingFinish.BarnIron,true);
        }

        private void BuildWeighingTable(Transform bench)
        {
            JoinedWorktop(bench,new Vector2(2.82f,.683f),1.017f,.082f,5,.118f,BarnBoards,1524);
            TableLegs(bench,1.256f,.246f,.946f,new Vector2(.128f,.116f),.94f,BarnOldWood,true);
            TableEndRails(bench,1.256f,.55f,.855f,.156f,BarnTimber);
            TableEndRails(bench,1.256f,.55f,.28f,.105f,BarnOldWood);
            foreach (float z in new[] {-.259f,.259f})
                ShapedBarnTimber(bench,"Long apron seated into the legs",new Vector3(0,.855f,z),
                    new Vector3(2.53f,.156f,.068f),BarnTimber,BuildingFinish.BarnWood,edgeWear:.62f);
            ShapedBarnTimber(bench,"Low rear stretcher",new Vector3(0,.251f,-.246f),
                new Vector3(2.57f,.112f,.088f),BarnOldWood,BuildingFinish.BarnWood,edgeWear:.55f);
            foreach (float x in new[] {-1.256f,1.256f})
                foreach (float y in new[] {.286f,.819f,.881f})
                    TablePeg(bench,new Vector3(x,y,.304f),Vector3.forward,.012f);
        }

        private void BuildOrderingTable(Transform desk,Color oak,Color frame)
        {
            JoinedWorktop(desk,new Vector2(2.12f,.83f),.88f,.060f,4,.098f,oak,1568);
            TableLegs(desk,.94f,.31f,.827f,new Vector2(.104f,.105f),.72f,frame);
            TableEndRails(desk,.94f,.697f,.753f,.129f,oak);
            ShapedBarnTimber(desk,"Back rail of the writing desk",new Vector3(0,.753f,-.318f),
                new Vector3(1.92f,.129f,.070f),oak,BuildingFinish.BarnWood,edgeWear:.51f);
            foreach (Vector2 section in new[] {new Vector2(-.938f,.048f),new Vector2(.619f,.938f)})
                ShapedBarnTimber(desk,"Front apron outside the drawer opening",new Vector3((section.x+section.y)*.5f,.75f,.324f),
                    new Vector3(section.y-section.x,.134f,.076f),oak,BuildingFinish.BarnWood,edgeWear:.48f);
            ShapedBarnTimber(desk,"Rail just above the drawer",new Vector3(.334f,.804f,.325f),
                new Vector3(.57f,.035f,.071f),oak,BuildingFinish.BarnWood,edgeWear:.43f);
            FittedTableDrawer(desk,new Vector3(.334f,.726f,.365f),.538f,.115f,Color.Lerp(oak,BarnRepairWood,.19f));
            foreach (float x in new[] {-.94f,.94f})
                TablePeg(desk,new Vector3(x,.751f,.363f),Vector3.forward,.0092f);
        }

        private void BuildBundlingTable(Transform bench)
        {
            JoinedWorktop(bench,new Vector2(1.84f,.72f),1.020f,.120f,4,.101f,HubPine,1621);
            TableLegs(bench,.78f,.25f,.919f,new Vector2(.137f,.134f),.94f,HubEndgrain);
            TableEndRails(bench,.78f,.556f,.815f,.168f,HubEndgrain);
            TableEndRails(bench,.78f,.556f,.259f,.119f,HubEndgrain);
            ShapedBarnTimber(bench,"Solid rear apron bracing the legs",new Vector3(0,.817f,-.262f),
                new Vector3(1.64f,.170f,.100f),HubEndgrain,BuildingFinish.BarnWood,edgeWear:.64f);
            foreach (Vector2 section in new[] {new Vector2(-.82f,-.75f),new Vector2(-.315f,.82f)})
                ShapedBarnTimber(bench,"Front apron outside the tool drawer",new Vector3((section.x+section.y)*.5f,.817f,.261f),
                    new Vector3(section.y-section.x,.170f,.100f),HubEndgrain,BuildingFinish.BarnWood,edgeWear:.61f);
            ShapedBarnTimber(bench,"Upper drawer rail",new Vector3(-.532f,.876f,.262f),
                new Vector3(.439f,.051f,.099f),HubEndgrain,BuildingFinish.BarnWood);
            ShapedBarnTimber(bench,"Lower drawer rail",new Vector3(-.532f,.729f,.262f),
                new Vector3(.439f,.026f,.099f),HubEndgrain,BuildingFinish.BarnWood);
            foreach (float x in new[] {-.78f,.78f})
                foreach (float y in new[] {.264f,.790f,.849f})
                    TablePeg(bench,new Vector3(x,y,.318f),Vector3.forward,.0115f);
            for (int i = 0; i < 4; i++)
                ShapedBarnTimber(bench,"Stock shelf board",new Vector3(0,.296f,-.242f+i*.138f),
                    new Vector3(1.59f,.068f,.131f),HubSiding,BuildingFinish.BarnWood,edgeWear:.48f);
            FittedTableDrawer(bench,new Vector3(-.532f,.793f,.329f),.417f,.112f,HubSiding);
        }

        private void BuildWorkbenchVise(Transform bench,Vector3 at)
        {
            Transform vise = Group(bench,"Bolted iron workbench vise",at);
            Color iron = Hex(0x4e524b), steel = Hex(0x918b7c);
            BuildingBox(vise,"Cast foot seated on the bench",new Vector3(0,.014f,-.015f),
                new Vector3(.232f,.031f,.193f),iron,BuildingFinish.BarnIron);
            foreach (float x in new[] {-.094f,.094f})
                foreach (float z in new[] {-.086f,.050f})
                    Primitive(PrimitiveType.Cylinder,vise,"Set bolt and washer",new Vector3(x,.032f,z),
                        new Vector3(.024f,.006f,.024f),steel);
            foreach (float z in new[] {-.062f,.087f})
            {
                BuildingBox(vise,"Thick cast jaw",new Vector3(0,.083f,z),new Vector3(.192f,.108f,.053f),iron,BuildingFinish.BarnIron);
                float bite = z<0f ? .027f : -.027f;
                BuildingBox(vise,"Replaceable steel jaw plate",new Vector3(0,.129f,z+bite),
                    new Vector3(.191f,.029f,.014f),steel,BuildingFinish.ForgedSteel);
            }
            Transform screw = BarnTurnedMetal(vise,"Machined spindle and collar",new[] {
                new Vector2(0f,.011f),new Vector2(0f,.015f),new Vector2(.134f,.015f),
                new Vector2(.141f,.023f),new Vector2(.168f,.023f),new Vector2(.178f,.017f),new Vector2(.178f,.011f)
            },iron,BuildingFinish.BarnIron);
            screw.SetLocalPositionAndRotation(new Vector3(0,.054f,.062f),Quaternion.Euler(90f,0,0));
            var handle = new MeshDraft();
            handle.Tube(t=>new Vector3((t-.53f)*.244f,.040f+.049f*t,.226f),
                t=>Vector2.one*(.0068f+.006f*Mathf.Pow(Mathf.Abs(t*2f-1f),12f)),Vector3.forward,26,12,steel);
            Paint(ColoredMesh(vise,"Sliding crossbar with upset ends",handle,handle.VertexCount),Color.white,BuildingFinish.ForgedSteel,true);
        }
    }
}
