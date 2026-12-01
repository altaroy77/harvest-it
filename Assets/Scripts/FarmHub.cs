using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private const float HubFloor = .115f;
        private const float HubHighEave = 3.14f, HubLowEave = 2.44f;
        private const float HubWindowLeft = -1.87f, HubWindowRight = -.40f;
        private const float HubDoorLeft = .29f, HubDoorRight = 1.94f;
        private const float HubDoorHeight = 2.20f;
        private Transform farmHub;
        private GameObject tyingCradle, tyingPress;
        private BoxCollider twineUse;
        private TextMesh hubBalance, hubGrain, hubReceipt, meadowProgress, ridgeProgress;
        private static readonly Color HubSiding = Hex(0x9e7854), HubTrim = Hex(0x666d53);
        private static readonly Color HubEndgrain = Hex(0x644832), HubPine = Hex(0xb59061);
        private static readonly Color HubSteel = Hex(0x545e52);

        private void BuildFarmHub(Transform barn)
        {
            farmHub = Group(barn,"Farm workshop annex",FarmPlan.WorkshopOffset);
            float w = FarmPlan.WorkshopHalfWidth, d = FarmPlan.WorkshopHalfDepth;
            BuildingBox(farmHub,"Annex stone plinth",new Vector3(0,-.35f,0),
                new Vector3(w*2+.13f,.90f,d*2+.12f),Hex(0x938577),BuildingFinish.Stone);
            Box(farmHub,"Workshop floor collider",new Vector3(0,HubFloor-.095f,0),
                new Vector3(w*2+.025f,.19f,d*2+.055f),HubEndgrain,true);
            for (int i=0; i<20; i++)
            {
                float pitch = w*2/20;
                float x = -w+(i+.5f)*pitch;
                Color tone = Color.Lerp(HubPine,HubEndgrain,WheatField.Noise(i,685)*.27f);
                BuildingBox(farmHub,"Cut pine floorboard",new Vector3(x,HubFloor-.015f,0),
                    new Vector3(pitch-.006f,.042f,d*2),tone,BuildingFinish.Timber);
            }

            var east = Group(farmHub,"Outer workshop wall",new Vector3(w,0,0));
            east.localRotation = Quaternion.Euler(0,90f,0);
            HubBoards(east,-d,d,HubFloor,HubLowEave,0);
            HubBoards(farmHub,-w,w,HubFloor,HubLowEave,-d);
            HubBoards(farmHub,-w,HubWindowLeft,HubFloor,HubLowEave,d);
            HubBoards(farmHub,HubWindowLeft,HubWindowRight,HubFloor,1.22f,d);
            HubBoards(farmHub,HubWindowLeft,HubWindowRight,2.15f,HubLowEave,d);
            HubBoards(farmHub,HubWindowRight,HubDoorLeft,HubFloor,HubLowEave,d);
            HubBoards(farmHub,HubDoorLeft,HubDoorRight,HubDoorHeight,HubLowEave,d);
            HubBoards(farmHub,HubDoorRight,w,HubFloor,HubLowEave,d);

            foreach (float z in new[] {-d,d})
            {
                HubWood(farmHub,"Corner post",new Vector3(w,1.27f,z),new Vector3(.20f,2.41f,.20f),HubTrim);
                Beam(farmHub,"End roof beam",new Vector3(-w,HubHighEave-.09f,z),
                    new Vector3(w,HubLowEave-.09f,z),.14f,HubEndgrain);
            }
            BuildHubRoof(w,d);
            BuildHubWindow(d);
            BuildHubEntries(barn,w,d);

            BuildCatalogDesk(farmHub,new Vector3(-.79f,HubFloor,-1.80f));
            BuildHubDeskShelf();
            BuildHubBench();
            BuildHubLedger();
            BuildSeasonBoard();
        }

        private Transform HubWood(Transform parent,string name,Vector3 position,Vector3 scale,Color color,bool solid=false) =>
            BuildingBox(parent,name,position,scale,color,BuildingFinish.Timber,solid);

        private void HubBoards(Transform wall,float from,float to,float bottom,float top,float depth)
        {
            int count = Mathf.CeilToInt((to-from)/.235f);
            float pitch = (to-from)/count;
            for (int i=0; i<count; i++)
            {
                float x = from+(i+.5f)*pitch;
                Color tint = Color.Lerp(HubSiding,HubPine,WheatField.Noise(i,683)*.51f);
                HubWood(wall,"Wall planking",new Vector3(x,(bottom+top)*.5f,depth),
                    new Vector3(pitch+.002f,top-bottom,.142f),tint,true);
                if (bottom < .2f)
                    Box(wall,"Board seam",new Vector3(x+pitch*.5f,(bottom+top)*.5f,depth+.072f),
                        new Vector3(.012f,top-bottom,.008f),HubEndgrain*.81f);
            }
        }

        private void BuildHubRoof(float width,float depth)
        {
            var roof = Group(farmHub,"Lean-to metal roof",new Vector3(0,(HubHighEave+HubLowEave)*.5f,0));
            roof.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(HubLowEave-HubHighEave,width*2)*Mathf.Rad2Deg);
            Color zinc = Hex(0x626963), darkZinc = Hex(0x4c554f);
            float span = width * 2f + .135f;
            Box(roof,"Roof sheathing",new Vector3(.103f,-.044f,0),new Vector3(span,.11f,depth*2+.39f),
                HubEndgrain,true);
            for (int i=0; i<11; i++)
            {
                float z = (i-5)*.454f;
                Box(roof,"Weathered standing-seam panel",new Vector3(.103f,.026f,z),new Vector3(span,.045f,.455f),
                    Color.Lerp(zinc,darkZinc,WheatField.Noise(i,687)*.51f));
                Box(roof,"Raised sheet seam",new Vector3(.103f,.057f,z+.213f),new Vector3(span,.039f,.021f),darkZinc);
            }
            Box(roof,"Flashing against barn",new Vector3(-width+.104f,.084f,0),new Vector3(.17f,.17f,depth*2+.43f),darkZinc);
            Box(roof,"Drip edge",new Vector3(width+.154f,-.013f,0),new Vector3(.082f,.107f,depth*2+.40f),darkZinc);
            var caps = new MeshDraft();
            foreach (float face in new[] {-depth,depth})
            {
                Vector3 a = new Vector3(-width,HubLowEave-.045f,face);
                Vector3 b = new Vector3(width,HubLowEave-.045f,face);
                Vector3 c = new Vector3(-width,HubHighEave-.04f,face);
                caps.Triangle(a,b,c,HubSiding);
                caps.Triangle(c,b,a,HubEndgrain);
            }
            ColoredMesh(farmHub,"Closed timber end caps",caps);
            for (int i=0; i<5; i++)
            {
                float z=(i-2)*1.06f;
                Beam(farmHub,"Exposed roof rafter",new Vector3(-width,HubHighEave-.13f,z),
                    new Vector3(width,HubLowEave-.13f,z),.10f,HubEndgrain);
            }
        }

        private void BuildHubWindow(float z)
        {
            float middle = (HubWindowLeft+HubWindowRight)*.5f, span = HubWindowRight-HubWindowLeft;
            var sash = Group(farmHub,"Workshop window",new Vector3(middle,1.688f,z));
            foreach (float x in new[] {-span*.5f,span*.5f})
                HubWood(sash,"Window casing",new Vector3(x,0,0),new Vector3(.12f,1.05f,.24f),HubTrim,true);
            foreach (float y in new[] {-.482f,.482f})
                HubWood(sash,"Window rail",new Vector3(0,y,0),new Vector3(span+.21f,.093f,.24f),HubTrim,true);
            HubWood(sash,"Wide sill",new Vector3(0,-.487f,-.05f),new Vector3(span+.29f,.068f,.42f),HubPine);
            HubWood(sash,"Old window mullion",new Vector3(0,0,0),new Vector3(.061f,.88f,.08f),HubTrim,true);
            var casement = Group(sash,"Prop-open window sash",new Vector3(-.67f,0,.011f));
            casement.localRotation = Quaternion.Euler(0,-33f,0);
            foreach (float y in new[] {-.398f,.025f,.398f})
                HubWood(casement,"Sash bar",new Vector3(.30f,y,0),new Vector3(.64f,.046f,.06f),HubPine);
            HubWood(casement,"Moving sash stile",new Vector3(.613f,0,0),new Vector3(.052f,.85f,.06f),HubPine);
            Box(casement,"Casement latch",new Vector3(.58f,-.071f,-.044f),new Vector3(.09f,.033f,.038f),HubSteel);
        }

        private void BuildHubEntries(Transform barn,float w,float d)
        {
            float entry = FarmPlan.WorkshopJoin;
            foreach (float z in new[] {entry-.92f,entry+.92f})
                HubWood(barn,"Annex passage jamb",new Vector3(3.21f,1.16f,z),new Vector3(.30f,2.28f,.15f),HubEndgrain,true);
            HubWood(barn,"Annex passage lintel",new Vector3(3.21f,2.26f,entry),new Vector3(.31f,.16f,1.98f),HubEndgrain,true);
            HubWood(farmHub,"Shared doorway threshold",new Vector3(-w,HubFloor-.042f,entry-FarmPlan.WorkshopOffset.z),
                new Vector3(.42f,.087f,1.68f),HubPine,true);

            float center = (HubDoorLeft+HubDoorRight)*.5f;
            foreach (float x in new[] {HubDoorLeft-.055f,HubDoorRight+.055f})
                HubWood(farmHub,"Workshop door casing",new Vector3(x,1.15f,d),
                    new Vector3(.13f,2.24f,.27f),HubTrim,true);
            HubWood(farmHub,"Workshop door header",new Vector3(center,HubDoorHeight+.035f,d),
                new Vector3(1.89f,.13f,.27f),HubTrim,true);
            HubWood(farmHub,"Workshop name plate",new Vector3(center,2.31f,d+.144f),
                new Vector3(1.20f,.23f,.04f),HubPine);
            WorldText(farmHub,"Workshop lettering",new Vector3(center,2.39f,d+.167f),"Мастерская",1f,.15f,true);
            var hinge = Group(farmHub,"Open plank workshop door",new Vector3(HubDoorRight,0f,d+.161f));
            hinge.localRotation=Quaternion.Euler(0,101f,0);
            for (int i=0; i<8; i++)
                HubWood(hinge,"Workshop door plank",new Vector3(-.095f-i*.185f,1.11f,0),
                    new Vector3(.178f,2.01f,.082f),Color.Lerp(HubTrim,HubSiding,(i%3)*.10f),true);
            Beam(hinge,"Door diagonal brace",new Vector3(-1.38f,.34f,.070f),new Vector3(-.14f,1.89f,.070f),.084f,HubEndgrain);
            foreach (float y in new[] {.51f,1.81f})
                Box(hinge,"Long wrought hinge",new Vector3(-.24f,y,-.066f),new Vector3(.49f,.070f,.035f),HubSteel);
            Box(hinge,"Door latch",new Vector3(-1.29f,1.21f,-.087f),new Vector3(.15f,.046f,.071f),HubSteel);

            Vector3 foot = FarmLandscape.OnGround(farmHub.TransformPoint(new Vector3(center,0,d+.88f)),.024f);
            Vector3 sill = farmHub.TransformPoint(new Vector3(center,HubFloor-.029f,d-.03f));
            var ramp = HubWood(farmHub,"Workshop doorstep",farmHub.InverseTransformPoint((sill+foot)*.5f),
                new Vector3(1.76f,.087f,(sill-foot).magnitude+.08f),HubPine,true);
            ramp.rotation = Quaternion.FromToRotation(Vector3.forward,foot-sill);
        }

        private void BuildHubBench()
        {
            var bench = Group(farmHub,"Bundling workbench",new Vector3(1.73f,HubFloor,-1.04f));
            bench.localRotation=Quaternion.Euler(0,-90f,0);
            HubWood(bench,"Scarred work surface",new Vector3(0,.96f,0),new Vector3(1.84f,.12f,.72f),HubPine,true);
            HubWood(bench,"Workbench apron",new Vector3(0,.81f,.26f),new Vector3(1.67f,.18f,.12f),HubEndgrain);
            HubWood(bench,"Tool shelf",new Vector3(0,.29f,-.05f),new Vector3(1.62f,.08f,.51f),HubSiding);
            foreach (float x in new[] {-.78f,.78f})
            foreach (float z in new[] {-.25f,.25f})
                HubWood(bench,"Workbench leg",new Vector3(x,.46f,z),new Vector3(.13f,.93f,.13f),HubEndgrain);
            Box(bench,"Drawer pull",new Vector3(-.55f,.81f,.334f),new Vector3(.18f,.04f,.05f),HubSteel);
            HubWood(bench,"Oiled peg rail",new Vector3(0,1.37f,-.29f),new Vector3(1.56f,.29f,.075f),HubEndgrain);
            for (int i=0; i<5; i++)
                Box(bench,"Hammered peg",new Vector3(-.64f+i*.32f,1.41f,-.219f),
                    new Vector3(.029f,.034f,.096f),HubSteel);
            var hammer = Group(bench,"Hammer",new Vector3(-.63f,1.29f,-.195f));
            hammer.localRotation=Quaternion.Euler(0,0,-13f);
            HubWood(hammer,"Ash handle",new Vector3(0,-.075f,0),new Vector3(.049f,.292f,.035f),HubPine);
            Box(hammer,"Forged head",new Vector3(0,.08f,0),new Vector3(.213f,.072f,.076f),HubSteel);
            Beam(bench,"Open ended spanner",new Vector3(-.31f,1.42f,-.185f),new Vector3(-.27f,1.14f,-.176f),.04f,HubSteel);
            Box(bench,"Spanner jaws",new Vector3(-.31f,1.41f,-.187f),new Vector3(.114f,.058f,.034f),HubSteel);
            var saw = Group(bench,"Hand saw on the peg rail",new Vector3(.41f,1.351f,-.187f));
            saw.localRotation=Quaternion.Euler(0,0,-12f);
            var blade = new MeshDraft();
            blade.Quad(new Vector3(-.276f,.045f,0),new Vector3(.201f,.077f,0),new Vector3(.211f,-.099f,0),
                new Vector3(-.276f,-.052f,0),Hex(0x6d746a));
            for (int i=0; i<12; i++)
            {
                float x=-.274f+i*.041f, y=-.052f-i*.004f;
                blade.Triangle(new Vector3(x,y,0),new Vector3(x+.040f,y-.004f,0),new Vector3(x+.027f,y-.022f,0),
                    HubSteel);
            }
            ColoredMesh(saw,"Handsaw blade and teeth",blade);
            foreach (float y in new[] {-.076f,.056f})
                HubWood(saw,"Contoured saw grip",new Vector3(.257f,y,0),new Vector3(.151f,.049f,.061f),HubPine);
            HubWood(saw,"Saw grip end",new Vector3(.314f,-.011f,0),new Vector3(.050f,.144f,.063f),HubPine);
            Crate(bench,new Vector3(-.46f,.34f,-.024f),.27f);
            Crate(bench,new Vector3(.43f,.34f,-.027f),.30f);
            var vise = Group(bench,"Bench vise",new Vector3(-.66f,1.03f,.25f));
            Box(vise,"Vise base",new Vector3(0,.012f,0),new Vector3(.27f,.072f,.21f),HubSteel);
            foreach (float z in new[] {-.072f,.075f})
                Box(vise,"Vise jaw",new Vector3(0,.096f,z),new Vector3(.195f,.12f,.061f),HubSteel);
            Box(vise,"Vise screw",new Vector3(0,.052f,.131f),new Vector3(.04f,.04f,.18f),HubSteel);
            Box(vise,"Vise handle",new Vector3(0,.052f,.23f),new Vector3(.29f,.025f,.027f),HubSteel);

            twineDisplay=Group(bench,"Twine and bundling station",new Vector3(.43f,1.026f,.075f));
            BuildTwineSpool(twineDisplay);
            twineUse = Action(twineDisplay,"Work with twine",Vector3.zero,Vector3.one,FarmAction.Tie).GetComponent<BoxCollider>();
            BuildBundlingEquipment(bench);
        }

        private void BuildBundlingEquipment(Transform bench)
        {
            Transform cradle = Group(bench,"Tying cradle and twine guides",new Vector3(-.097f,1.022f,.05f));
            tyingCradle = cradle.gameObject;
            Color oak = Hex(0x9b713f), blue = Hex(0x526762), brass = Hex(0xb3945c);
            HubWood(cradle,"Trough base",new Vector3(0,.024f,0),new Vector3(.656f,.052f,.316f),oak);
            foreach (float x in new[] {-.252f,.207f})
            foreach (float side in new[] {-1f,1f})
            {
                var jaw = HubWood(cradle,"Splayed oak cradle jaw",new Vector3(x,.097f,side*.098f),
                    new Vector3(.094f,.164f,.043f),HubPine);
                jaw.localEulerAngles=Vector3.right*(side*37f);
                Box(cradle,"Jaw iron mounting shoe",new Vector3(x,.050f,side*.10f),
                    new Vector3(.127f,.031f,.092f),blue);
                Primitive(PrimitiveType.Cylinder,cradle,"Bent bolt cap",new Vector3(x,.066f,side*.126f),
                    new Vector3(.023f,.006f,.023f),brass);
            }
            Box(cradle,"Twine guide post",new Vector3(.295f,.085f,-.09f),new Vector3(.043f,.124f,.053f),blue);
            var guide = new MeshDraft();
            guide.Tube(t=>new Vector3(.295f+Mathf.Cos(t*Mathf.PI*2f)*.034f,.151f+Mathf.Sin(t*Mathf.PI*2f)*.034f,-.087f),
                t=>Vector2.one*.0067f,Vector3.forward,26,8,brass,true);
            ColoredMesh(cradle,"Brass twine eye",guide);

            Transform press = Group(cradle,"Lever tying press",Vector3.zero);
            tyingPress = press.gameObject;
            foreach (float x in new[] {-.272f,.218f})
            {
                Box(press,"Cast lever pedestal",new Vector3(x,.151f,-.122f),new Vector3(.075f,.227f,.079f),blue);
                Box(press,"Bolted foot",new Vector3(x,.052f,-.119f),new Vector3(.128f,.036f,.105f),HubSteel);
                Transform joint = Primitive(PrimitiveType.Cylinder,press,"Pivot bushing",new Vector3(x,.268f,-.122f),
                    new Vector3(.086f,.050f,.086f),brass).transform;
                joint.localEulerAngles=Vector3.forward*90f;
                Beam(press,"Leather-lined compression arm",new Vector3(x,.273f,-.121f),new Vector3(x,.205f,.126f),.048f,blue);
                HubWood(press,"Rounded press shoe",new Vector3(x,.193f,.072f),new Vector3(.093f,.046f,.134f),HubEndgrain);
            }
            Beam(press,"Lever cross shaft",new Vector3(-.33f,.273f,-.122f),new Vector3(.276f,.273f,-.122f),.041f,HubSteel);
            Vector3 from = new Vector3(-.29f,.273f,-.122f), end = new Vector3(-.31f,.408f,.144f);
            Beam(press,"Press handle bar",from,end,.035f,blue);
            Transform grip = Primitive(PrimitiveType.Cylinder,press,"Turned ash handle",end,
                new Vector3(.054f,.072f,.054f),oak).transform;
            grip.localRotation=Quaternion.FromToRotation(Vector3.up,end-from);
        }

        internal void SyncBundlingStation(FarmState state)
        {
            int rank = state.progress.Rank(FarmSkill.Tie);
            bool equipped = state.Owns(Purchase.Twine);
            twineDisplay.gameObject.SetActive(equipped);
            tyingCradle.SetActive(equipped && rank >= 1);
            tyingPress.SetActive(rank >= 2);
            twineUse.center = rank == 0 ? new Vector3(0,.116f,0) : new Vector3(-.29f,.198f,-.013f);
            twineUse.size = rank == 0 ? new Vector3(.44f,.27f,.38f) : new Vector3(1.20f,.44f,.47f);
        }

        private void BuildTwineSpool(Transform parent)
        {
            var twine = new MeshDraft();
            Color jute = Hex(0xb28a59), dark = Hex(0x68472c);
            twine.TurnedProfile(new[]
            {
                new Vector2(.009f,.062f),new Vector2(.009f,.117f),new Vector2(.025f,.137f),
                new Vector2(.191f,.135f),new Vector2(.217f,.127f),new Vector2(.224f,.066f),
                new Vector2(.207f,.060f)
            },Vector3.up,40,dark);
            for (int i=0; i<19; i++)
            {
                float height=.021f+i*.0108f, offset=i*.48f;
                float radius=.133f+.010f*Mathf.Sin(i*Mathf.PI/19f);
                Vector3 Wind(float t)
                {
                    float a=t*Mathf.PI*2f+offset;
                    return new Vector3(Mathf.Cos(a)*radius,height+.0038f*Mathf.Sin(a+offset),Mathf.Sin(a)*radius);
                }
                twine.Tube(Wind,t=>new Vector2(.0080f,.0067f)*(1f+.12f*Mathf.Cos(t*Mathf.PI*44f+offset)),
                    Vector3.up,66,6,Color.Lerp(jute,dark,WheatField.Noise(i,295)*.43f),true);
            }
            for (int i=0; i<6; i++)
            {
                float r=.074f+i*.0118f, y=.226f+.006f*Mathf.Sin(i*Mathf.PI/5f);
                twine.Tube(t=>new Vector3(Mathf.Cos(t*Mathf.PI*2f)*r,y+.0016f*Mathf.Cos(t*Mathf.PI*10f+i),
                        Mathf.Sin(t*Mathf.PI*2f)*r),
                    t=>Vector2.one*.0064f,Vector3.up,46,6,Color.Lerp(dark,jute,.51f+i*.068f),true);
            }
            for (int i=0; i<3; i++)
            {
                float y=.077f+i*.035f, tilt=.044f+(i%2)*.012f;
                twine.Tube(t=>new Vector3(Mathf.Cos(t*6.283185f)*.146f,y+Mathf.Sin(t*6.283185f+i)*tilt,
                        Mathf.Sin(t*6.283185f)*.146f),
                    t=>Vector2.one*.0070f,Vector3.up,46,6,jute*1.08f,true);
            }
            Vector3 Tail(float t)
            {
                float u=1f-t;
                return u*u*u*new Vector3(.067f,.051f,.130f)
                    +3f*u*u*t*new Vector3(.23f,.001f,.23f)
                    +3f*u*t*t*new Vector3(.08f,.000f,.323f)
                    +t*t*t*new Vector3(-.064f,.008f,.224f);
            }
            twine.Tube(Tail,t=>Vector2.one*.006f,Vector3.up,26,6,Color.Lerp(jute,dark,.31f));
            ColoredMesh(parent,"Hollow wound jute with a loose end",twine);
        }

        private void BuildHubDeskShelf()
        {
            var shelf = Group(farmHub,"Shelf above the order desk",new Vector3(-.90f,1.72f,-2.116f));
            HubWood(shelf,"Pine shelf",Vector3.zero,new Vector3(1.71f,.083f,.332f),HubEndgrain);
            foreach (float x in new[] {-.63f,.63f})
                Beam(shelf,"Shelf brace",new Vector3(x,-.244f,-.085f),new Vector3(x,-.020f,.113f),.060f,HubEndgrain);
            for (int i=0; i<3; i++)
            {
                var scrap = Group(shelf,"Spare working book",new Vector3(-.46f,.048f+i*.046f,.034f));
                scrap.localRotation = Quaternion.Euler(0,(i-1)*7f,0);
                SmallShelfBook(scrap,.205f-i*.019f,.112f,Color.Lerp(Hex(0x76614e),Hex(0x53695b),i*.5f));
            }
            var oiler = Group(shelf,"Small tin oil can",new Vector3(.45f,.070f,.012f));
            Primitive(PrimitiveType.Cylinder,oiler,"Oiler body",Vector3.up*.067f,new Vector3(.203f,.076f,.203f),HubSteel);
            Primitive(PrimitiveType.Sphere,oiler,"Oiler rounded shoulder",Vector3.up*.143f,
                new Vector3(.197f,.081f,.196f),HubSteel);
            Beam(oiler,"Oiler gooseneck",new Vector3(0,.147f,0),new Vector3(.183f,.268f,.026f),.027f,HubSteel);
        }

        private void BuildHubLedger()
        {
            var stand = Group(farmHub,"Ledger stand under the window",new Vector3(-1.22f,HubFloor,1.85f));
            stand.localRotation = Quaternion.Euler(0,180f,0);
            HubWood(stand,"Ledger stand shelf",new Vector3(0,.82f,0),new Vector3(1.27f,.105f,.58f),HubEndgrain,true);
            foreach (float x in new[] {-.53f,.53f})
                HubWood(stand,"Ledger stand leg",new Vector3(x,.41f,0),new Vector3(.10f,.83f,.43f),HubSiding);
            HubWood(stand,"Cleat behind the reading rest",new Vector3(0,.962f,-.098f),
                new Vector3(.66f,.179f,.091f),HubSiding);
            var book = Group(stand,"Open farm ledger",new Vector3(0,1.022f,.058f));
            book.localRotation=Quaternion.Euler(-46f,0f,0f)*Quaternion.LookRotation(Vector3.up,Vector3.forward);
            book.localScale=Vector3.one*.67f;
            HubWood(book,"Inclined reading board",new Vector3(0f,-.038f,.008f),
                new Vector3(1.25f,.057f,.666f),HubEndgrain);
            HubWood(book,"Low lip supporting the ledger",new Vector3(0f,-.004f,-.323f),
                new Vector3(1.21f,.028f,.029f),HubTrim);
            BoundBook(book,.564f,.286f,Hex(0x415e61),FarmBookKind.Ledger);
            Color ink=Hex(0x3f4540), note=Hex(0x3d5360);
            const float print=.062f;
            BookCopy(book,"Ledger heading",new Vector3(-.282f,print,.240f),"Дневник хозяйства",.500f,.063f,ink);
            BookCopy(book,"Ledger delivery heading",new Vector3(.282f,print,.240f),"Дела во дворе",.474f,.061f,ink);
            BookCopy(book,"Balance label",new Vector3(-.282f,print,.138f),"Монеты",.440f,.032f,ink);
            BookCopy(book,"Grain label",new Vector3(-.282f,print,-.012f),"Зерно на складе",.440f,.032f,ink);
            hubBalance=BookCopy(book,"Fixed-size balance",new Vector3(-.282f,print,.091f),"9999999999",.400f,.065f,ink);
            hubGrain=BookCopy(book,"Fixed-size grain stock",new Vector3(-.282f,print,-.061f),"9999999999",.400f,.065f,ink);
            hubReceipt=BookCopy(book,"Fixed-size delivery and telephone note",new Vector3(.282f,print,.124f),
                "Ключ под синей коробкой\n+9999999999 монет",.46f,.129f,note,true);
            hubBalance.text=hubGrain.text="0";
            hubReceipt.text="Амбар открыт";
        }

        private void BuildSeasonBoard()
        {
            var board = Group(farmHub,"Field progress board",new Vector3(2.148f,1.63f,.78f));
            board.localRotation=Quaternion.Euler(0,-90f,0);
            HubWood(board,"Season board backing",Vector3.zero,new Vector3(1.56f,.86f,.092f),HubEndgrain);
            HubWood(board,"Season board face",new Vector3(0,0,.052f),new Vector3(1.46f,.764f,.036f),HubSiding);
            Box(board,"Season map paper",new Vector3(0,.005f,.075f),new Vector3(1.33f,.637f,.012f),Hex(0xe9d6ad));
            WorldText(board,"Field progress heading",new Vector3(0,.288f,.086f),"Ход уборки",.80f,.133f,true);
            for (int i=0; i<2; i++)
            {
                float x = i==0 ? .335f : -.335f;
                DrawHubField(board,i,new Vector3(x,.029f,.088f));
                WorldText(board,"Field plan name",new Vector3(x,-.107f,.088f),i==0?"Ближнее поле":"Дальнее поле",
                    .576f,.068f);
                TextMesh progress = WorldText(board,"Field progress",new Vector3(x,-.184f,.088f),"0,0%",.53f,.103f,true);
                if (i==0) meadowProgress=progress;
                else ridgeProgress=progress;
                Box(board,"Paper pin",new Vector3(x,.293f,.094f),new Vector3(.025f,.027f,.017f),HubSteel);
            }
        }

        private void DrawHubField(Transform board,int plot,Vector3 center)
        {
            FarmPlan.Parcel parcel=FarmPlan.Plots[plot];
            Vector2 origin=(parcel.Min+parcel.Max)*.5f;
            float scale=.242f/(parcel.Max.y-parcel.Min.y);
            var draft = new MeshDraft();
            Vector3 Map(Vector2 point) => center+new Vector3(-(point.x-origin.x)*scale,(point.y-origin.y)*scale,0);
            for (int i=0; i<parcel.Edge.Length; i++)
            {
                Vector3 a=Map(parcel.Edge[i]), b=Map(parcel.Edge[(i+1)%parcel.Edge.Length]);
                Vector3 stroke=Vector3.Cross(Vector3.forward,b-a).normalized*.0044f;
                draft.Triangle(center,a,b,plot==0?Hex(0xcaaa6e):Hex(0xbda577));
                draft.Quad(a-stroke+Vector3.forward*.001f,b-stroke+Vector3.forward*.001f,
                    b+stroke+Vector3.forward*.001f,a+stroke+Vector3.forward*.001f,Hex(0x665342));
            }
            ColoredMesh(board,"Outline of the actual field",draft);
        }

        private void RefreshFarmHub(FarmState state,float meadow,float ridge,string shipments)
        {
            hubBalance.text=state.coins.ToString();
            hubGrain.text=state.Stock(Product.Wheat).ToString();
            catalogueBalance.text=$"Счёт в хозяйстве   {state.coins} монет";
            string note = state.machine switch
            {
                MachineStage.Ringing => "Звонит телефон\nу дороги",
                MachineStage.Heard => "Ключ под синей\nкоробкой у сарая",
                MachineStage.BoxOpened => "Ключ на полке\nу сарая",
                MachineStage.HasKey => "Ключ от сарая\nнайден",
                _ => shipments.Replace("  +","\n+")
            };
            hubReceipt.text=note;
            SetText(meadowProgress,$"{meadow:0.0}%",.53f,.103f);
            SetText(ridgeProgress,state.PlotOpen(1)?$"{ridge:0.0}%":"Закрыто",.53f,.103f);
        }

        internal Vector3 FarmSpawn(Vector3 position, bool onLoft = false)
        {
            bool loft = onLoft && IsOverLoft(position);
            bool workshop = FarmPlan.InWorkshop(position);
            if (loft)
                position.y = LoftY + .025f;
            else if (workshop)
                position.y = farmHub.position.y + HubFloor + .018f;
            else if (TryBarnSupport(position, out float height))
                position.y = height + .018f;
            else
                position = FarmLandscape.OnGround(position,.065f);
            Physics.SyncTransforms();
            if (!Physics.CheckCapsule(position+Vector3.up*.29f,position+Vector3.up*1.41f,
                .28f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                return position;
            if (loft)
                return LoftLadder.Upper;
            return workshop ? farmHub.TransformPoint(new Vector3(-.05f,HubFloor+.018f,.53f))
                : FarmLandscape.OnGround(Spawn,.065f);
        }
    }
}
