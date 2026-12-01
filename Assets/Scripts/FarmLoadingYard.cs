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

            BuildLoadingPlatform(yard,Surface);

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

        private void BuildLoadingPlatform(Transform yard,System.Func<Vector2,float> surface)
        {
            const float low = FarmPlan.LoadingFoot, bend = FarmPlan.LoadingCrest, end = FarmPlan.LoadingEnd;
            const float left = FarmPlan.LoadingLeft, right = FarmPlan.LoadingRight, middle = (left+right)*.5f;
            const float deck = .284f, boardThickness = .043f;
            Vector2 worldAt = new Vector2(yard.position.x,yard.position.z);
            float foot = surface(worldAt+new Vector2(FarmPlan.LoadingEntryLeft,low))+.008f;
            float Height(float z) => Mathf.Lerp(foot,deck,Mathf.InverseLerp(low,bend,z));
            Vector3 Edge(float z,bool rightSide)
            {
                FarmPlan.LoadingEdges(z,out float a,out float b);
                return new Vector3(rightSide ? b : a,Height(z),z);
            }
            var walk = new MeshDraft();
            Slab(low,bend,7);
            Slab(bend,end,11);
            Mesh mesh = walk.Create("Continuous loading deck and approach");
            loadingDeck = yard.gameObject.AddComponent<MeshCollider>();
            loadingDeck.sharedMesh = mesh;

            void Slab(float from,float to,int rows)
            {
                Vector3 a = Edge(from,false), b = Edge(from,true), c = Edge(to,true), d = Edge(to,false);
                walk.Quad(a,d,c,b,Color.white);
                Vector3 down = Vector3.down*.102f;
                if (from==low)
                    walk.Quad(a,b,b+down,a+down,Color.white);
                if (to==end)
                    walk.Quad(d,d+down,c+down,c,Color.white);
                walk.Quad(a,a+down,d+down,d,Color.white);
                walk.Quad(b,c,c+down,b+down,Color.white);
                float pitch = (to-from)/rows;
                float angle = Mathf.Atan2(Height(to)-Height(from),to-from)*Mathf.Rad2Deg;
                for (int i=0;i<rows;i++)
                {
                    float z = from+(i+.5f)*pitch;
                    FarmPlan.LoadingEdges(z,out float west,out float east);
                    Color board = Color.Lerp(BarnOldWood,BarnRepairWood,.19f+.62f*WheatField.Noise(i,from==low?4934:4937));
                    Transform plank = ShapedBarnTimber(yard,i==4 ? "Replacement oak tread" : "Rough-sawn loading plank",
                        new Vector3((west+east)*.5f,Height(z)-boardThickness*.5f,z),
                        new Vector3(east-west,boardThickness,pitch/Mathf.Cos(angle*Mathf.Deg2Rad)-.0065f),
                        i==4 ? Color.Lerp(board,BarnRepairWood,.39f) : board,BuildingFinish.BarnWood,edgeWear:.38f);
                    plank.localRotation = Quaternion.Euler(-angle,0,0);
                }
            }

            foreach (float x in new[] {left+.09f,right-.09f})
            {
                float footX = x < middle ? FarmPlan.LoadingEntryLeft+.07f : FarmPlan.LoadingEntryRight-.07f;
                Vector3 from = new Vector3(footX,foot-.091f,low+.02f);
                Vector3 to = new Vector3(x,deck-.091f,bend);
                BarnBeam(yard,"Sloped loading-ramp stringer",from,to,.108f,BarnOldWood);
                ShapedBarnTimber(yard,"Heavy sill under the loading deck",new Vector3(x,deck-.109f,(bend+end)*.5f),
                    new Vector3(.161f,.150f,end-bend),BarnOldWood,BuildingFinish.BarnWood,edgeWear:.44f);
                foreach (float z in new[] {bend+.10f,4.76f,end-.08f})
                    DeckFoot(x,z);
            }

            void DeckFoot(float x,float z)
            {
                float ground = surface(worldAt+new Vector2(x,z));
                BuildingBox(yard,"Dressed stone bearing under an oak post",new Vector3(x,ground+.007f,z),
                    new Vector3(.244f,.107f,.249f),Hex(0x83786a),BuildingFinish.FoundationStone);
                float top = deck-.130f, sole = ground+.05f;
                ShapedBarnTimber(yard,"Oak post bearing on a stone pad",new Vector3(x,(sole+top)*.5f,z),
                    new Vector3(.147f,top-sole,.151f),BarnTimber,BuildingFinish.BarnWood,edgeWear:.41f);
            }

            ShapedBarnTimber(yard,"Oak apron across the back of the dock",new Vector3(middle,deck-.10f,end-.066f),
                new Vector3(right-left,.191f,.122f),BarnTimber,BuildingFinish.BarnWood,edgeWear:.42f);
            BuildingBox(yard,"Bent iron on the cargo transfer edge",new Vector3(right-.004f,deck-.026f,(bend+end)*.5f),
                new Vector3(.024f,.075f,end-bend-.10f),BarnIron,BuildingFinish.BarnIron);
            for (int pin=0;pin<9;pin++)
            {
                float z = bend+.14f+pin*.222f;
                Box(yard,"Set rivet in the loading edge",new Vector3(right+.010f,deck-.034f,z),
                    new Vector3(.008f,.019f,.019f),Hex(0x796f5d));
            }

            BuildLoadingRailAndShelf(yard,deck,end,left,right);
        }

        private void BuildLoadingRailAndShelf(Transform yard,float deck,float end,float left,float right)
        {
            float span = right-left, middle = (left+right)*.5f;
            float back = end-.113f;
            foreach (float x in new[] {left+.085f,right-.126f})
            {
                ShapedBarnTimber(yard,"Pegged post of the loading guard",new Vector3(x,deck+.467f,back),
                    new Vector3(.139f,1.06f,.137f),BarnTimber,BuildingFinish.BarnWood,true,edgeWear:.44f);
                BuildingBox(yard,"Old iron strap round the loading post",new Vector3(x,deck+.09f,back),
                    new Vector3(.146f,.056f,.148f),BarnIron,BuildingFinish.BarnIron);
                BarnFastener(yard,new Vector3(x,deck+.832f,back+.070f),.015f);
            }
            ShapedBarnTimber(yard,"Rounded top rail facing the yard",new Vector3(middle-.017f,deck+.864f,back),
                new Vector3(span-.095f,.108f,.091f),BarnOldWood,BuildingFinish.BarnWood,true,edgeWear:.63f);
            float shelfCenter = left+.43f;
            const float shelfWidth = .69f;
            ShapedBarnTimber(yard,"Oak cleat supporting the crate ledge",new Vector3(shelfCenter,deck+.460f,back-.08f),
                new Vector3(shelfWidth,.082f,.107f),BarnOldWood,BuildingFinish.BarnWood,edgeWear:.39f);
            for (int i=0;i<4;i++)
                ShapedBarnTimber(yard,"Deep plank of the crate ledge",new Vector3(shelfCenter,deck+.522f,back-.515f+i*.142f),
                    new Vector3(shelfWidth,.065f,.138f),Color.Lerp(BarnTimber,BarnRepairWood,.36f+i*.10f),
                    BuildingFinish.BarnWood,true,edgeWear:.41f);
            ShapedBarnTimber(yard,"Middle post behind the loading ledge",new Vector3(shelfCenter+.285f,deck+.45f,back),
                new Vector3(.111f,.91f,.119f),BarnTimber,BuildingFinish.BarnWood,true,edgeWear:.39f);
            foreach (float x in new[] {left+.085f,shelfCenter+.285f})
                BarnBeam(yard,"Diagonal brace below the crate ledge",new Vector3(x,deck+.226f,back),
                    new Vector3(x,deck+.497f,back-.499f),.067f,BarnOldWood);
            Action(yard,"Space for the transport crate",new Vector3(shelfCenter,deck+.556f,back-.337f),
                new Vector3(.66f,.151f,.54f),FarmAction.LoadingShelf);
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
