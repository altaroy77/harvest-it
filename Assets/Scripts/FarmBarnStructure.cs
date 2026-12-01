using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private static readonly Color BarnInnerBoard = Hex(0xa18562);
        private static readonly Color BarnOldWood = Hex(0x6f5842);
        private static readonly Color BarnRepairWood = Hex(0xb1946e);

        private Transform BarnBeam(Transform parent,string name,Vector3 start,Vector3 end,float thickness,
            Color tint,BuildingFinish finish = BuildingFinish.BarnWood)
        {
            Vector3 axis = end - start;
            Transform beam = BuildingBox(parent,name,(start + end)*.5f,
                new Vector3(thickness,axis.magnitude,thickness),tint,finish);
            beam.localRotation = Quaternion.FromToRotation(Vector3.up,axis);
            return beam;
        }

        private void BarnDecking(Transform parent,float left,float right,float back,float front,float top,
            float thickness,int courses,int seed)
        {
            float pitch = (right-left)/courses;
            float depth = front-back;
            int pieces = depth > 7f ? 4 : 2;
            for (int i = 0; i < courses; i++)
            {
                float x = left + (i+.5f)*pitch;
                float start = back;
                for (int j = 0; j < pieces; j++)
                {
                    int key = i*5+j;
                    float end = j == pieces-1 ? front : back + depth/pieces*
                        (j+1+(WheatField.Noise(key,seed+7)-.5f)*.61f);
                    float tone = .18f + WheatField.Noise(key,seed)*.52f;
                    Color wood = Color.Lerp(BarnBoards,BarnOldWood,tone);
                    bool replacement = (i >= 8 && i <= 10 && j == pieces-1) || (i == 31 && j == 1);
                    BuildingBox(parent,replacement ? "Replacement floorboard" : "Staggered floorboard",
                        new Vector3(x,top-thickness*.5f,(start+end)*.5f),
                        new Vector3(pitch-.006f,thickness,end-start-.006f),
                        replacement ? Color.Lerp(wood,BarnRepairWood,.67f) : wood,BuildingFinish.BarnWood);
                    start = end;
                }
            }
        }

        private void BarnGateHanger(Transform leaf,float x)
        {
            float rail = BarnGateHeight - FarmPlan.BarnFloor - .044f + .043f;
            BuildingBox(leaf,"Forged roller strap",new Vector3(x,rail-.163f,.131f),
                new Vector3(.105f,.361f,.030f),BarnIron,BuildingFinish.BarnIron);
            Transform wheel = Primitive(PrimitiveType.Cylinder,leaf,"Sliding-door roller",
                new Vector3(x,rail+.029f,.185f),new Vector3(.157f,.024f,.157f),BarnIron).transform;
            wheel.localRotation = Quaternion.Euler(90f,0f,0f);
            Paint(wheel,Hex(0x56514a),BuildingFinish.BarnIron);
            foreach (float y in new[] {rail-.07f,rail-.228f})
                Box(leaf,"Door strap rivet",new Vector3(x,y,.152f),new Vector3(.037f,.034f,.015f),Hex(0x786a54));
        }

        private void BarnGatePull(Transform leaf,float x)
        {
            const float y = 1.34f;
            const float z = .123f;
            for (int side = -1; side <= 1; side += 2)
                BuildingBox(leaf,"Latch backplate",new Vector3(x,y+side*.111f,z),
                    new Vector3(.078f,.082f,.026f),BarnIron,BuildingFinish.BarnIron);
            var grip = new MeshDraft();
            grip.Tube(t=>new Vector3(x,y + (t-.5f)*.235f,z+.015f+.086f*Mathf.Sin(t*Mathf.PI)),
                t=>Vector2.one*.016f,Vector3.right,14,9,Hex(0x565149));
            Paint(ColoredMesh(leaf,"Bent iron gate pull",grip),Color.white,BuildingFinish.BarnIron,true);
        }

        private void DressBarnStructure(Transform barn)
        {
            const float west = FarmPlan.BarnLeft, east = FarmPlan.BarnRight, rear = FarmPlan.BarnBack;
            float top = BarnEave-.10f;
            foreach (float z in new[] {-8.66f,-6.50f,-5.17f,-4.46f,-2.55f,-1.27f,1.19f})
            {
                BarnBeam(barn,"West wall framing stud",new Vector3(west+.166f,FarmPlan.BarnFloor,z),
                    new Vector3(west+.166f,top,z),.149f,BarnTimber);
                if (z < -1f)
                    BarnBeam(barn,"East wall framing stud",new Vector3(east-.164f,FarmPlan.BarnFloor,z),
                        new Vector3(east-.164f,top,z),.149f,BarnTimber);
            }
            foreach (float x in new[] {-9.31f,-6.49f,-3.80f,-1.24f,1.54f})
                BarnBeam(barn,"Rear framing stud",new Vector3(x,FarmPlan.BarnFloor,rear+.164f),
                    new Vector3(x,top,rear+.164f),.151f,BarnTimber);
            BarnBeam(barn,"West timber sill rail",new Vector3(west+.15f,.244f,rear+.18f),
                new Vector3(west+.15f,.244f,FarmPlan.BarnFront-.14f),.175f,BarnOldWood);
            BarnBeam(barn,"Rear timber sill rail",new Vector3(west+.19f,.244f,rear+.15f),
                new Vector3(east-.19f,.244f,rear+.15f),.175f,BarnOldWood);

            foreach (float x in new[] {-9.76f,-.58f,2.85f})
            {
                float side = x < -5f ? 1f : -1f;
                BarnBeam(barn,"Loft post knee brace",new Vector3(x,2.42f,LoftEdge-.20f),
                    new Vector3(x+side*.68f,3.04f,LoftEdge-.20f),.148f,BarnOldWood);
            }
            BuildingBox(barn,"Sistered timber at the loft rim",new Vector3(-3.85f,2.99f,LoftEdge+.118f),
                new Vector3(3.90f,.232f,.068f),BarnRepairWood,BuildingFinish.BarnWood);
            foreach (float x in new[] {-5.63f,-4.56f,-3.1f,-2.06f})
                Box(barn,"Old square washer",new Vector3(x,2.985f,LoftEdge+.160f),
                    new Vector3(.069f,.069f,.024f),BarnIron);

            float slope = (BarnPeak-BarnEave)/((east-west)*.5f);
            foreach (float x in new[] {-9.5f,-7.77f,-5.64f,-3.75f,-1.86f,.27f,2.0f})
            {
                float y = BarnPeak - Mathf.Abs(x-FarmPlan.BarnMid)*slope - .218f;
                var purlin = BuildingBox(barn,"Longitudinal roof purlin",new Vector3(x,y,(rear+FarmPlan.BarnFront)*.5f),
                    new Vector3(.143f,.208f,FarmPlan.BarnFront-rear+.61f),BarnOldWood,BuildingFinish.BarnWood);
                purlin.localRotation = Quaternion.Euler(0f,0f,Mathf.Sign(FarmPlan.BarnMid-x)*26f);
            }
            foreach (float z in new[] {-8.67f,-7.40f,-5.92f,-4.38f,-2.92f,-1.36f,.09f,1.58f,2.73f})
                foreach (float x in new[] {west,east})
                    BarnBeam(barn,"Exposed rafter tail",new Vector3(x,4.49f,z),
                        new Vector3(x+Mathf.Sign(x-FarmPlan.BarnMid)*.44f,4.275f,z),.104f,BarnOldWood);

            AddBarnRepairs(barn);
        }

        private void AddBarnRepairs(Transform barn)
        {
            Transform repair = Group(barn,"Family siding repairs",new Vector3(FarmPlan.BarnLeft+.102f,0,-.18f));
            repair.localRotation = Quaternion.Euler(0f,90f,0f);
            foreach (float x in new[] {-.31f,-.035f,.25f})
            {
                float length = .68f + (x+.31f)*.31f;
                BuildingBox(repair,"Hand-fitted board patch",new Vector3(x,.23f+length*.5f,.024f),
                    new Vector3(.261f,length,.053f),Color.Lerp(BarnRepairWood,BarnInnerBoard,.42f),BuildingFinish.BarnWood);
                foreach (float y in new[] {.35f,.13f+length})
                    Box(repair,"Dark repair nail",new Vector3(x+.071f,y,.054f),new Vector3(.019f,.019f,.012f),BarnIron);
            }
            BarnBeam(repair,"Diagonal cleat over old split",new Vector3(-.57f,.66f,.066f),
                new Vector3(.41f,1.07f,.066f),.075f,BarnBoards);
            Transform note = Group(repair,"Family repair note",new Vector3(.43f,1.51f,.044f));
            note.localRotation = Quaternion.Euler(0f,0f,-5f);
            Box(note,"Yellowed corner-torn paper",Vector3.zero,new Vector3(.385f,.238f,.006f),Hex(0xcab387));
            Box(note,"Pin holding the repair note",new Vector3(.019f,.096f,.010f),new Vector3(.021f,.020f,.017f),BarnIron);
            WorldText(note,"David's note by the mended siding",new Vector3(0,.068f,.0065f),
                "Эти доски менял отец.\nПока держатся.\nДэвид",.33f,.155f,true).color = Hex(0x514735);
        }
    }
}
