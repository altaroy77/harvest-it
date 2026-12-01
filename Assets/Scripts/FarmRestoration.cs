using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private Transform millTower, millRoof, bakeryWalls;
        private GameObject millShelter, bakeryCanopy, ovenBoarding;

        private void SyncRestoration(bool mill, bool bakery)
        {
            millShelter.SetActive(mill);
            bakeryCanopy.SetActive(bakery);
            ovenBoarding.SetActive(!bakery);
            Paint(millTower,Hex(mill ? 0xe4cfab : 0xb9ad91),BuildingFinish.Stone);
            Paint(millRoof,Hex(mill ? 0xa56045 : 0x79594b),BuildingFinish.Shingles);
            Paint(bakeryWalls,Hex(bakery ? 0xe4c898 : 0xb5a180),BuildingFinish.Plaster);
        }

        private void BuildMillGrainFeed(Transform station)
        {
            Color oak = Hex(0x94714d), frame = Hex(0x765437), rim = Hex(0xc5a06a), iron = Hex(0x64675b);
            BuildingBox(station,"Old hopper platform",new Vector3(0,.087f,0),new Vector3(.98f,.17f,.75f),
                oak,BuildingFinish.Timber);
            foreach (float x in new[] {-.31f,.31f})
            foreach (float z in new[] {-.245f,.245f})
            {
                BuildingBox(station,"Hopper support leg",new Vector3(x,.506f,z),new Vector3(.096f,.69f,.096f),
                    frame,BuildingFinish.Timber);
                Primitive(PrimitiveType.Cylinder,station,"Hopper support bolt",new Vector3(x,.746f,z+Mathf.Sign(z)*.051f),
                    new Vector3(.036f,.008f,.036f),iron).transform.localEulerAngles=Vector3.right*90f;
            }
            BuildingBox(station,"Old hopper floor",new Vector3(0,.685f,0),new Vector3(.47f,.055f,.37f),frame,BuildingFinish.Timber);
            var boards = new MeshDraft();
            for (int face = 0; face < 4; face++)
            {
                float sign = face % 2 == 0 ? 1f : -1f;
                bool side = face < 2;
                Vector3 Point(float t,float across)
                {
                    float x = Mathf.Lerp(.23f,.39f,t), z = Mathf.Lerp(.177f,.321f,t), y = Mathf.Lerp(.705f,1.13f,t);
                    return side ? new Vector3(x*sign,y,z*across) : new Vector3(x*across,y,z*sign);
                }
                for (int i = 0; i < 5; i++)
                {
                    float a = -1f+i*.4f, b = a+.389f;
                    Color tone = Color.Lerp(oak,rim,WheatField.Noise(face*5+i,714)*.43f);
                    boards.Quad(Point(0,a),Point(0,b),Point(1,b),Point(1,a),tone);
                }
            }
            ColoredMesh(station,"Sloped timber sides of the open hopper",boards);
            foreach (float side in new[] {-1f,1f})
            {
                BuildingBox(station,"Hopper rim long rail",new Vector3(side*.374f,1.131f,0),
                    new Vector3(.088f,.10f,.706f),rim,BuildingFinish.Timber);
                BuildingBox(station,"Hopper rim end rail",new Vector3(0,1.131f,side*.319f),
                    new Vector3(.66f,.10f,.082f),rim,BuildingFinish.Timber);
            }
            Box(station,"Sliding iron feed gate",new Vector3(0,.708f,-.22f),new Vector3(.252f,.163f,.094f),iron);
            Box(station,"Feed gate handle",new Vector3(0,.741f,-.288f),new Vector3(.168f,.035f,.055f),frame);
        }

        private GameObject BuildMillShelter(Transform station)
        {
            Transform shelter = Group(station,"Covered grain intake and flour shelf",Vector3.zero);
            BuildWorkCanopy(shelter,1.67f,new Vector3(0,2.44f,1.02f),new Vector3(0,2.06f,-1.12f),
                Hex(0x9b6247),false);
            Color pine = Hex(0xa98250), iron = Hex(0x656857);
            var chute = Group(shelter,"Mill flour chute",new Vector3(.46f,.90f,.44f));
            chute.localEulerAngles=Vector3.right*-27f;
            BuildingBox(chute,"Chute floor",Vector3.zero,new Vector3(.31f,.052f,.79f),pine,BuildingFinish.Timber);
            foreach (float side in new[] {-1f,1f})
                BuildingBox(chute,"Grain chute wall",new Vector3(side*.17f,.069f,0),
                    new Vector3(.044f,.19f,.79f),pine,BuildingFinish.Timber);
            Box(chute,"Steel spout lip",new Vector3(0,-.013f,-.412f),new Vector3(.39f,.075f,.112f),iron);
            Beam(shelter,"Diagonal chute stand",new Vector3(.48f,.16f,.48f),new Vector3(.45f,.79f,.50f),.083f,pine);
            for (int i = 0; i < 3; i++)
                BuildingBox(shelter,"Low flour pallet board",new Vector3(.279f+i*.155f,.071f,.04f),
                    new Vector3(.146f,.08f,.51f),pine,BuildingFinish.Timber);
            Transform sack = ParcelModel(shelter,Product.Flour,"Canvas bag on the new flour pallet");
            sack.localPosition=new Vector3(.47f,.37f,.03f);
            sack.localEulerAngles=Vector3.up*13f;
            return shelter.gameObject;
        }

        private GameObject BuildBakeryCanopy(Transform bakery)
        {
            Transform canopy = Group(bakery,"Bakery work apron with a tiled porch",new Vector3(.23f,0,0));
            BuildWorkCanopy(canopy,2.81f,new Vector3(0,2.46f,-1.976f),new Vector3(0,2.10f,-4.04f),
                Hex(0xa9674b),true);

            var bench = Group(canopy,"Outdoor bread cooling bench",new Vector3(1.03f,0,-2.62f));
            Color oak = Hex(0x886141), slat = Hex(0xbe965e);
            foreach (float x in new[] {-.31f,.31f})
            foreach (float z in new[] {-.175f,.175f})
                BuildingBox(bench,"Splayed oak bench leg",new Vector3(x,.41f,z),new Vector3(.085f,.86f,.085f),
                    oak,BuildingFinish.Timber);
            for (int i = 0; i < 6; i++)
                BuildingBox(bench,"Cooling rack slat",new Vector3(0,.88f,(i-2.5f)*.075f),
                    new Vector3(.75f,.049f,.059f),slat,BuildingFinish.Timber);
            foreach (float z in new[] {-.19f,.19f})
                BuildingBox(bench,"Cooling rack edge",new Vector3(0,.815f,z),new Vector3(.76f,.087f,.054f),
                    oak,BuildingFinish.Timber);
            var peel = Group(bench,"Wooden bread peel",new Vector3(.20f,.067f,-.24f));
            peel.localEulerAngles = Vector3.forward*-14f;
            BuildingBox(peel,"Flat paddle blade",new Vector3(0,.18f,0),new Vector3(.214f,.289f,.019f),
                slat,BuildingFinish.Timber);
            Beam(peel,"Long ash handle",new Vector3(0,.31f,0),new Vector3(0,1.070f,0),.042f,slat);
            return canopy.gameObject;
        }

        private GameObject BuildOvenBoarding(Transform oven)
        {
            Transform damage = Group(oven,"Rough planks across the cold oven",Vector3.zero);
            Color scrap = Hex(0x79614b);
            foreach (float angle in new[] {-22f,27f})
            {
                Transform board = BuildingBox(damage,"Loose shutter plank",new Vector3(0,.82f,-.604f+angle*.0011f),
                    new Vector3(.87f,.121f,.044f),scrap,BuildingFinish.Timber);
                board.localEulerAngles=Vector3.forward*angle;
            }
            return damage.gameObject;
        }

        private void BuildWorkCanopy(Transform parent, float width, Vector3 high, Vector3 low, Color tile, bool wallMounted)
        {
            Color timber = Hex(0x8c633e), edge = Hex(0xad8251);
            Vector3 slope = high-low;
            Transform deck = BuildingBox(parent,"Timber deck under the tiled roof",(high+low)*.5f,
                new Vector3(width,.103f,slope.magnitude),timber,BuildingFinish.Timber,true);
            deck.localRotation=Quaternion.FromToRotation(Vector3.forward,slope);
            for (int course = 0; course < 7; course++)
            {
                float t = (course+.5f)/7;
                var tiles = BuildingBox(parent,"Overlapping terracotta roof course",Vector3.Lerp(low,high,t)+Vector3.up*.067f,
                    new Vector3(width+.064f,.059f,slope.magnitude/7+.025f),Color.Lerp(tile,Hex(0xc2815b),((course*3)%7)*.047f),
                    BuildingFinish.Shingles);
                tiles.localRotation=deck.localRotation;
            }
            BuildingBox(parent,"Deep front fascia and drip edge",low-Vector3.up*.028f,
                new Vector3(width+.075f,.166f,.123f),edge,BuildingFinish.Timber);
            BuildingBox(parent,wallMounted ? "Wall ledger" : "Rear header",high-Vector3.up*.107f,
                new Vector3(width-.05f,.159f,.141f),timber,BuildingFinish.Timber);
            foreach (float side in new[] {-1f,1f})
            {
                float x = side*(width*.5f-.125f);
                AddCanopyPost(parent,x,low.z+.086f,low.y-.048f,timber);
                if (!wallMounted)
                    AddCanopyPost(parent,x,high.z-.12f,high.y-.16f,timber);
                Beam(parent,"Front knee brace",new Vector3(x,low.y-.58f,low.z+.086f),
                    new Vector3(x-side*.39f,low.y-.13f,low.z+.086f),.087f,timber);
                Beam(parent,"Long side brace",new Vector3(x,low.y-.61f,low.z+.086f),
                    new Vector3(x,low.y-.013f,low.z+.54f),.068f,timber);
            }
        }

        private void AddCanopyPost(Transform parent, float x, float z, float top, Color timber)
        {
            Vector3 at = new Vector3(x,0,z);
            float ground = parent.InverseTransformPoint(FarmLandscape.OnGround(parent.TransformPoint(at),-.045f)).y;
            BuildingBox(parent,"Rubble foot under the canopy post",new Vector3(x,ground+.061f,z),
                new Vector3(.248f,.151f,.244f),Hex(0xa8997b),BuildingFinish.Stone);
            BuildingBox(parent,"Square timber canopy post",new Vector3(x,(ground+top+.10f)*.5f,z),
                new Vector3(.14f,top-ground-.10f,.14f),timber,BuildingFinish.Timber,true);
        }
    }
}
