using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private void BuildLoadingYard(Transform barn)
        {
            Transform yard = Group(barn,"Market van pullout and loading apron",Vector3.zero);
            Vector2 space = FarmPlan.MarketBay;
            Physics.SyncTransforms();
            float Surface(Vector2 point)
            {
                var sample = new Ray(new Vector3(point.x,barn.position.y+.54f,point.y),Vector3.down);
                return (barnRamp.Raycast(sample,out RaycastHit ramp,1.65f) ? ramp.point.y
                    : FarmLandscape.BarnYardSurfaceHeight(point.x,point.y))-barn.position.y;
            }

            var setts = new MeshDraft();
            for (int row=0;row<6;row++)
                for (int col=0;col<10;col++)
                {
                    int key = row*17+col;
                    if ((row==0 || row==5 || col==0 || col==9) && WheatField.Noise(key,4901)<.20f)
                        continue;
                    float x = space.x-3.60f+(col-4.5f)*.215f+(row%2==0?-.051f:.051f);
                    float z = space.y+(row-2.5f)*.173f+(WheatField.Noise(key,4907)-.5f)*.016f;
                    var center = new Vector2(x-barn.position.x,z-barn.position.z);
                    float grade = Surface(new Vector2(x,z));
                    float top = grade+Mathf.Lerp(.003f,.014f,WheatField.Noise(key,4909));
                    Color stone = Color.Lerp(Hex(0x9d8d78),Hex(0xb9ad96),WheatField.Noise(key,4919));
                    Vector2 span = new Vector2(Mathf.Lerp(.188f,.210f,WheatField.Noise(key,4923)),.144f+.026f*WheatField.Noise(key,4931));
                    AddFieldstone(setts,center,span,top-.076f,top,stone,4937+key,(color,_)=>color,edgeBreak:.43f);
                }
            Paint(ColoredMesh(yard,"Worn stone setts beside the van's rear doors",setts),Color.white,
                BuildingFinish.FoundationStone,true);

            foreach (float side in new[] {-1f,1f})
            {
                var point = space+new Vector2(-FarmPlan.MarketBackAxle-.379f,side*FarmPlan.MarketWheelOffset);
                var chock = Group(yard,"Timber wheel stop staked into the packed yard",
                    new Vector3(point.x-barn.position.x,Surface(point),point.y-barn.position.z));
                ShapedBarnTimber(chock,"Broken-in oak wheel stop",new Vector3(0,.039f,0),
                    new Vector3(.195f,.108f,.337f),Hex(0x665342),BuildingFinish.BarnWood,true,edgeWear:.70f);
                foreach (float pin in new[] {-.123f,.127f})
                    BuildingBox(chock,"Square spike head sunk into the oak",new Vector3(-.027f,.0945f,pin),
                        new Vector3(.032f,.009f,.031f),BarnIron,BuildingFinish.BarnIron);
                BuildingBox(chock,"Worn inner cheek that meets the rear wheel",new Vector3(.095f,.035f,0),
                    new Vector3(.005f,.070f,.211f),Hex(0x93806a),BuildingFinish.BarnWood);
            }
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
    }
}
