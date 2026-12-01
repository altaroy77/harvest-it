using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private readonly Transform[] workshopDoors = new Transform[2];
        private Transform hiddenBox, key, shedLock, catalogPrint, notebookPrint, trailerPad;
        internal Transform PhoneMount { get; private set; }
        internal FarmHandset Handset { get; private set; }
        internal Renderer PhoneLamp { get; private set; }
        internal Transform CatalogBook { get; private set; }
        internal Transform NotebookBook { get; private set; }
        internal FarmTractor Tractor { get; private set; }
        internal FarmSupplyRun SupplyRun { get; private set; }

        private void BuildWorkshop(FarmState state)
        {
            BuildPhoneBooth();
            Vector3 at = FarmLandscape.OnGround(new Vector3(-67.4f, 0, -31.4f), -.025f);
            Transform shed = Group(root, "Tractor shed", at);
            Color boards = Hex(0x807d62), dark = Hex(0x514f41), trim = Hex(0xa19775), iron = Hex(0x484d4b);
            BuildingBox(shed, "Back boards", new Vector3(0, 1.43f, -2.52f), new Vector3(5.4f,2.88f,.18f), boards, BuildingFinish.Timber, true);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                BuildingBox(shed, "Shed side", new Vector3(side*2.65f,1.43f,0), new Vector3(.17f,2.88f,5.1f), boards, BuildingFinish.Timber, true);
                BuildingBox(shed, "Door jamb siding", new Vector3(side*2.27f,1.43f,2.46f), new Vector3(.75f,2.88f,.21f), boards, BuildingFinish.Timber,true);
                BuildingBox(shed, "Shed corner post", new Vector3(side*2.67f,1.41f,2.57f), new Vector3(.19f,2.88f,.23f), trim, BuildingFinish.Timber);
                workshopDoors[i] = Group(shed, "Workshop door pivot", new Vector3(side*1.905f,0,2.56f));
                for (int plank = 0; plank < 10; plank++)
                    BuildingBox(workshopDoors[i], "Gate plank", new Vector3(-side*(.097f+plank*.185f),1.344f,0),
                        new Vector3(.184f,2.57f,.147f), Color.Lerp(Hex(0x757458),Hex(0x919076),WheatField.Noise(plank+i*19,61)), BuildingFinish.Timber);
                Box(workshopDoors[i], "Gate collision", new Vector3(-side*.95f,1.34f,0),new Vector3(1.9f,2.57f,.09f),boards,true)
                    .GetComponent<Renderer>().enabled = false;
                foreach (float y in new[] {.35f, 1.33f, 2.34f})
                    BuildingBox(workshopDoors[i], "Gate rail", new Vector3(-side*.94f,y,.092f), new Vector3(1.82f,.12f,.10f), dark, BuildingFinish.Timber);
                Transform diagonal = BuildingBox(workshopDoors[i], "Diagonal brace", new Vector3(-side*.95f,1.35f,.078f),
                    new Vector3(.128f,2.39f,.08f), trim, BuildingFinish.Timber);
                diagonal.localRotation = Quaternion.Euler(0,0,side*35f);
                foreach (float y in new[] {.42f,2.18f})
                    Box(workshopDoors[i], "Hinge strap", new Vector3(-side*.31f,y,.15f), new Vector3(.58f,.093f,.028f), iron);
            }
            BuildingBox(shed, "Header beam", new Vector3(0,2.76f,2.53f), new Vector3(5.43f,.27f,.25f), dark, BuildingFinish.Timber);
            Roof(shed,5.84f,5.69f,2.89f,1.05f,Hex(0x767566),Hex(0x55574d));
            shedLock = Group(shed, "Shed padlock", new Vector3(0,1.22f,2.785f));
            Box(shedLock, "Hasp", new Vector3(0,.15f,-.044f),new Vector3(.45f,.095f,.075f),iron);
            Box(shedLock, "Padlock body", Vector3.zero,new Vector3(.218f,.165f,.081f),Hex(0xb29762));
            Box(shedLock, "Keyhole", new Vector3(0,-.013f,.043f),new Vector3(.031f,.045f,.004f),dark);
            foreach (float side in new[] {-.062f,.062f})
                Box(shedLock, "Shackle upright", new Vector3(side,.105f,0),new Vector3(.027f,.103f,.027f),iron);
            Box(shedLock, "Shackle crown", new Vector3(0,.151f,0),new Vector3(.144f,.029f,.029f),iron);
            Action(shed,"Padlocked shed doors",new Vector3(0,1.23f,2.82f),new Vector3(1.36f,1.24f,.27f),FarmAction.Shed);

            Transform shelf = Group(shed, "Key shelter shelf", new Vector3(2.51f,.89f,2.85f));
            BuildingBox(shelf, "Shelf board", new Vector3(0,0,.165f),new Vector3(.84f,.084f,.51f),trim,BuildingFinish.Timber);
            Beam(shelf, "Shelf bracket",new Vector3(-.25f,-.38f,-.02f),new Vector3(-.25f,-.031f,.36f),.065f,dark);
            Beam(shelf, "Shelf bracket",new Vector3(.25f,-.38f,-.02f),new Vector3(.25f,-.031f,.36f),.065f,dark);
            hiddenBox = Group(shelf,"Blue parts box",new Vector3(0,.21f,.19f));
            BuildingBox(hiddenBox,"Blue painted wood",Vector3.zero,new Vector3(.50f,.31f,.34f),Hex(0x48677f),BuildingFinish.Timber);
            BuildingBox(hiddenBox,"Lid",new Vector3(0,.154f,0),new Vector3(.545f,.063f,.382f),Hex(0x66849a),BuildingFinish.Timber);
            Box(hiddenBox,"Metal tag clip",new Vector3(.04f,0,.174f),new Vector3(.115f,.047f,.012f),iron);
            key = Group(shelf,"Shed key",new Vector3(-.03f,.061f,.19f));
            Color brass = Hex(0xc9a66e);
            Primitive(PrimitiveType.Cylinder,key,"Key bow",new Vector3(-.074f,0,0),new Vector3(.077f,.011f,.077f),brass);
            Primitive(PrimitiveType.Cylinder,key,"Key bow center",new Vector3(-.074f,.013f,0),new Vector3(.035f,.002f,.035f),dark);
            Box(key,"Key shaft",new Vector3(.013f,0,0),new Vector3(.136f,.017f,.027f),brass);
            Box(key,"Key tooth",new Vector3(.063f,0,-.017f),new Vector3(.026f,.017f,.034f),brass);
            Action(shelf,"Box and shelf for the key",new Vector3(0,.21f,.29f),new Vector3(.65f,.52f,.45f),FarmAction.Hideaway);
            var bay = new Vector3(at.x,0f,at.z);
            Tractor = new FarmTractor(this, root, bay, state);
            SupplyRun = new FarmSupplyRun(this, root, state);
            ShowWorkshop(state,1f);
        }

        private void BuildPhoneBooth()
        {
            Transform booth = Group(root,"Roadside telephone booth",FarmLandscape.OnGround(new Vector3(-49.3f,0,-29.3f),.04f));
            booth.localRotation = Quaternion.Euler(0f,-9f,0f);
            Color red = Hex(0x9c5844), old = Hex(0x7d4838), metal = Hex(0x535f5b), stone = Hex(0xa69b87);
            BuildingBox(booth,"Stone footing",new Vector3(0,-.05f,0),new Vector3(1.50f,.26f,1.55f),stone,BuildingFinish.Stone,true);
            BuildingBox(booth,"Booth floor",new Vector3(0,.096f,0),new Vector3(1.34f,.08f,1.39f),old,BuildingFinish.Timber,true);
            foreach (int side in new[] {-1,1})
            {
                foreach (int end in new[] {-1,1})
                    BuildingBox(booth,"Painted steel post",new Vector3(side*.63f,1.19f,end*.645f),
                        new Vector3(.109f,2.24f,.104f),red,BuildingFinish.Timber,true);
                Box(booth,"Sheet metal lower panel",new Vector3(side*.636f,.46f,0),new Vector3(.069f,.67f,1.23f),old,true);
                foreach (float y in new[] {.83f,1.53f,2.18f})
                    Box(booth,"Window steel mullion",new Vector3(side*.634f,y,0),new Vector3(.074f,.061f,1.24f),red);
                Box(booth,"Window steel upright",new Vector3(side*.633f,1.56f,0),new Vector3(.059f,1.39f,.056f),red);
                Box(booth,"Window pane",new Vector3(side*.645f,1.55f,-.30f),new Vector3(.018f,1.34f,.53f),Hex(0x829490));
            }
            BuildingBox(booth,"Painted rear panel",new Vector3(0,1.16f,-.646f),new Vector3(1.3f,2.13f,.069f),old,BuildingFinish.Timber,true);
            Box(booth,"Enamel header",new Vector3(0,2.205f,.67f),new Vector3(1.29f,.33f,.081f),Hex(0xdacaa2));
            WorldText(booth,"Original booth lettering",new Vector3(0,2.303f,.715f),"ТЕЛЕФОН",.91f,.19f);
            BuildingBox(booth,"Hipped metal eave",new Vector3(0,2.41f,0),new Vector3(1.48f,.135f,1.53f),red,BuildingFinish.Shingles);
            Box(booth,"Raised roof",new Vector3(0,2.503f,.01f),new Vector3(1.23f,.098f,1.27f),old);
            PhoneMount = Group(booth,"Public handset",new Vector3(0,1.39f,-.52f));
            Box(PhoneMount,"Enamel telephone body",Vector3.zero,new Vector3(.37f,.55f,.192f),metal);
            Box(PhoneMount,"Dial bezel",new Vector3(.047f,-.10f,.108f),new Vector3(.205f,.22f,.035f),Hex(0xc1bba4));
            Transform dial = Primitive(PrimitiveType.Cylinder,PhoneMount,"Rotary dial",new Vector3(.047f,-.10f,.132f),
                new Vector3(.15f,.017f,.15f),old).transform;
            dial.localRotation = Quaternion.Euler(90f,0f,0f);
            for (int i = 0; i < 9; i++)
            {
                float angle = (i-4)*.60f;
                Box(PhoneMount,"Dial index",new Vector3(.047f+Mathf.Sin(angle)*.051f,-.10f+Mathf.Cos(angle)*.053f,.152f),
                    new Vector3(.018f,.018f,.008f),metal);
            }
            Handset = BuildHandset();
            PhoneLamp = Box(PhoneMount,"Incoming-call pilot",new Vector3(.087f,.158f,.108f),new Vector3(.074f,.036f,.029f),Hex(0xf6be66))
                .GetComponent<Renderer>();
            PhoneLamp.enabled = false;
            Action(booth,"Answer the payphone",new Vector3(0,1.41f,-.28f),new Vector3(.78f,1.04f,.46f),FarmAction.Phone);
        }

        private FarmHandset BuildHandset()
        {
            Color shell = Hex(0x29302e), grip = Hex(0x323937), rim = Hex(0x424845);
            Box(PhoneMount,"Handset hook bracket",new Vector3(-.191f,.081f,.083f),
                new Vector3(.109f,.045f,.059f),Hex(0x777d70));
            Box(PhoneMount,"Switch hook",new Vector3(-.229f,.083f,.128f),
                new Vector3(.036f,.026f,.061f),Hex(0x797e72));
            Transform body = Group(PhoneMount,"Black handset",new Vector3(-.231f,-.013f,.154f));
            Primitive(PrimitiveType.Capsule,body,"Bakelite grip",new Vector3(0,0,.020f),
                new Vector3(.055f,.145f,.061f),grip);
            foreach (float y in new[] {-.12f,.12f})
            {
                Primitive(PrimitiveType.Sphere,body,"Rounded receiver housing",new Vector3(0,y,-.002f),
                    new Vector3(.112f,.110f,.093f),shell);
                Transform face = Primitive(PrimitiveType.Cylinder,body,"Receiver cap",new Vector3(0,y,-.040f),
                    new Vector3(.087f,.011f,.087f),rim).transform;
                face.localRotation = Quaternion.Euler(90f,0f,0f);
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * Mathf.PI / 3f;
                    Box(body,"Receiver perforation",new Vector3(Mathf.Cos(angle)*.022f,y+Mathf.Sin(angle)*.022f,-.051f),
                        new Vector3(.006f,.006f,.002f),shell);
                }
            }
            Box(body,"Cord strain relief",new Vector3(0,-.169f,.01f),new Vector3(.025f,.036f,.023f),shell);
            return new FarmHandset(PhoneMount,body,colored,Hex(0x333632));
        }

        private void BuildCatalogDesk(Transform barn)
        {
            Transform desk = Group(barn,"Farm ordering desk",new Vector3(1.96f,.065f,-.55f));
            Color oak = Hex(0x896544), edge = Hex(0x4e4235), enamel = Hex(0x586952);
            BuildingBox(desk,"Desk top",new Vector3(0,.82f,0),new Vector3(2.12f,.12f,.83f),oak,BuildingFinish.Timber,true);
            foreach (float x in new[] {-.94f,.94f})
            foreach (float z in new[] {-.31f,.31f})
                BuildingBox(desk,"Desk leg",new Vector3(x,.41f,z),new Vector3(.093f,.78f,.094f),edge,BuildingFinish.Timber);
            Box(desk,"Letter drawer",new Vector3(.33f,.708f,.389f),new Vector3(.48f,.133f,.052f),oak);
            Box(desk,"Drawer handle",new Vector3(.33f,.715f,.43f),new Vector3(.12f,.035f,.045f),Hex(0xa78a58));
            Transform chair = Group(desk,"Wooden chair",new Vector3(-.32f,0,.79f));
            chair.localRotation = Quaternion.Euler(0f,-18f,0f);
            BuildingBox(chair,"Chair seat",new Vector3(0,.44f,0),new Vector3(.42f,.076f,.42f),oak,BuildingFinish.Timber);
            foreach (float x in new[] {-.166f,.166f})
            foreach (float z in new[] {-.16f,.16f})
                BuildingBox(chair,"Chair leg",new Vector3(x,.215f,z),new Vector3(.058f,.43f,.059f),edge,BuildingFinish.Timber);
            Box(chair,"Chair back",new Vector3(0,.793f,.177f),new Vector3(.40f,.146f,.059f),oak);
            foreach (float x in new[] {-.171f,.171f})
                Box(chair,"Chair upright",new Vector3(x,.65f,.174f),new Vector3(.053f,.43f,.057f),edge);
            Transform lamp = Group(desk,"Old desk lamp",new Vector3(.88f,.895f,-.30f));
            Primitive(PrimitiveType.Cylinder,lamp,"Lamp base",Vector3.zero,new Vector3(.245f,.039f,.235f),enamel);
            Beam(lamp,"Lamp post",new Vector3(.025f,.03f,0),new Vector3(.034f,.39f,0),.038f,edge);
            Beam(lamp,"Bent lamp arm",new Vector3(.034f,.39f,0),new Vector3(-.13f,.43f,.041f),.036f,edge);
            Primitive(PrimitiveType.Sphere,lamp,"Enamel shade",new Vector3(-.15f,.397f,.05f),new Vector3(.27f,.116f,.24f),enamel);
            Primitive(PrimitiveType.Cylinder,lamp,"Warm bulb plate",new Vector3(-.15f,.342f,.05f),new Vector3(.237f,.007f,.206f),Hex(0xf4db9e));
            CatalogBook = Group(desk,"Mail order catalogue",new Vector3(-.419f,.89f,-.025f));
            CatalogBook.localRotation = Quaternion.Euler(0,180f,0);
            Box(CatalogBook,"Cloth cover",Vector3.zero,new Vector3(1.15f,.038f,.672f),Hex(0x455b4d));
            Box(CatalogBook,"Left book leaf",new Vector3(-.276f,.025f,0),new Vector3(.541f,.030f,.636f),Hex(0xe4cfa6));
            Box(CatalogBook,"Right book leaf",new Vector3(.276f,.025f,0),new Vector3(.541f,.030f,.636f),Hex(0xf1dfb8));
            catalogPrint = Group(CatalogBook,"Catalogue print",new Vector3(0,.042f,0));
            catalogPrint.localRotation = Quaternion.Euler(90f,0f,0f);
            WorldText(catalogPrint,"Cover lettering",new Vector3(0,.23f,-.003f),"КАТАЛОГ\nЗЕМЛЕДЕЛЬЧЕСКИХ\nПРИНАДЛЕЖНОСТЕЙ",.82f,.43f)
                .transform.localRotation = Quaternion.identity;
            Action(CatalogBook,"Read the order catalogue",new Vector3(0,.08f,0),new Vector3(1.13f,.16f,.67f),FarmAction.Catalog);

            NotebookBook = Group(desk,"Master's notebook",new Vector3(.575f,.89f,.115f));
            NotebookBook.localRotation = Quaternion.Euler(0,184f,0);
            Box(NotebookBook,"Russet linen cover",Vector3.zero,new Vector3(.827f,.041f,.547f),Hex(0x795349));
            Box(NotebookBook,"Left ruled leaf",new Vector3(-.202f,.025f,0),new Vector3(.397f,.030f,.514f),Hex(0xefdfb9));
            Box(NotebookBook,"Right ruled leaf",new Vector3(.202f,.025f,0),new Vector3(.397f,.030f,.514f),Hex(0xf5e6c6));
            Box(NotebookBook,"Ribbon bookmark",new Vector3(.014f,.043f,-.242f),new Vector3(.025f,.004f,.147f),Hex(0xa36751));
            notebookPrint = Group(NotebookBook,"Ink and handwriting on the notebook",Vector3.zero);
            for (int i=0; i<6; i++)
                Box(notebookPrint,"Ink ruling",new Vector3(.201f,.0405f,.122f-i*.057f),new Vector3(.31f,.001f,.002f),Hex(0xd6c4a4));
            Transform title = Group(notebookPrint,"Handwritten notebook title",new Vector3(-.201f,.042f,0f));
            title.localRotation = Quaternion.Euler(90f,0f,0f);
            WorldText(title,"Master's notebook title",new Vector3(0,.135f,-.003f),"Тетрадь\nмастера",.32f,.25f,true)
                .transform.localRotation = Quaternion.identity;
            Action(NotebookBook,"Read the master's notebook",new Vector3(0,.066f,0),new Vector3(.817f,.12f,.538f),FarmAction.Notebook);
        }

        private void BuildTrailerPad()
        {
            trailerPad = Group(root,"Trailer unloading point",FarmLandscape.OnGround(FarmPlan.TrailerPad,.02f));
            Color wood = Hex(0x756047);
            for (int i=0; i<6; i++)
                BuildingBox(trailerPad,"Weathered approach board",
                    FarmLandscape.OnGround(trailerPad.position+new Vector3((i-2.5f)*.36f,0,0),.035f)-trailerPad.position,
                    new Vector3(.346f,.075f,2.4f),wood,BuildingFinish.Timber);
            WorldText(trailerPad,"Unloading point lettering",new Vector3(-1.43f,.835f,.124f),"Приём зерна",.87f,.23f,true);
            BuildingBox(trailerPad,"Unloading sign board",new Vector3(-1.43f,.71f,.083f),new Vector3(.96f,.32f,.077f),Hex(0xcdaf7f),BuildingFinish.Timber);
            BuildingBox(trailerPad,"Unloading sign stand",new Vector3(-1.43f,.358f,.075f),new Vector3(.081f,.70f,.084f),wood,BuildingFinish.Timber);
        }

        internal void ShowTrailerPad()
        {
            if (trailerPad == null)
                BuildTrailerPad();
        }

        internal void ShowWorkshop(FarmState state,float delta)
        {
            bool open = state.machine == MachineStage.Owned;
            for (int i = 0; i < workshopDoors.Length; i++)
            {
                Quaternion rotation = Quaternion.Euler(0, open ? i == 0 ? -105f : 105f : 0f,0);
                workshopDoors[i].localRotation = Quaternion.RotateTowards(workshopDoors[i].localRotation,rotation,delta*230f);
            }
            bool lifted = state.machine >= MachineStage.BoxOpened;
            hiddenBox.localPosition = Vector3.MoveTowards(hiddenBox.localPosition,
                lifted ? new Vector3(-.29f,.33f,.14f) : new Vector3(0,.21f,.19f),delta*1.6f);
            hiddenBox.localRotation = Quaternion.RotateTowards(hiddenBox.localRotation,
                lifted ? Quaternion.Euler(21f,0f,44f) : Quaternion.identity,delta*290f);
            bool showKey = state.machine == MachineStage.BoxOpened;
            if(key.gameObject.activeSelf!=showKey)
                key.gameObject.SetActive(showKey);
            if(shedLock.gameObject.activeSelf==open)
                shedLock.gameObject.SetActive(!open);
        }

        internal void FoldCatalogTitle(bool folded) => catalogPrint.gameObject.SetActive(!folded);
        internal void FoldNotebookTitle(bool folded) => notebookPrint.gameObject.SetActive(!folded);
    }
}
