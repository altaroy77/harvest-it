using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private Mesh looseWheat;
        private Material looseFinish;
        private readonly List<FarmUse> looseProps = new List<FarmUse>();
        private readonly Transform[] storedWheat = new Transform[15];
        private readonly Transform[] stockProps = new Transform[3];
        private Transform foldedLetter, openLetter, twineDisplay;
        private TextMesh ledger;
        private bool letterOpen;
        private int ledgerState = -1;
        private int shownWheat = -1, shownProducts = -1;
        private float ledgerNextUpdate;

        internal bool LetterOpen => letterOpen;

        private FarmUse Action(Transform parent, string name, Vector3 at, Vector3 size, FarmAction action)
        {
            Transform target = Group(parent, name, at);
            BoxCollider shape = target.gameObject.AddComponent<BoxCollider>();
            shape.isTrigger = true;
            shape.size = size;
            FarmUse use = target.gameObject.AddComponent<FarmUse>();
            use.Action = action;
            return use;
        }

        private TextMesh WorldText(Transform parent, string name, Vector3 at, string message,
            float width, float height, bool handwriting = false)
        {
            Transform anchor = Group(parent, name, at);
            anchor.localRotation = Quaternion.Euler(0, 180f, 0);
            TextMesh text = anchor.gameObject.AddComponent<TextMesh>();
            text.font = handwriting ? Resources.Load<Font>("Letters/Caveat") : null;
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.color = Hex(0x243849);
            text.fontSize = handwriting ? 91 : 76;
            text.characterSize = .1f;
            text.anchor = TextAnchor.UpperCenter;
            text.alignment = TextAlignment.Center;
            text.lineSpacing = 1.16f;
            SetText(text, message, width, height);
            return text;
        }

        private static void SetText(TextMesh text, string value, float width, float height)
        {
            text.text = value;
            text.transform.localScale = Vector3.one;
            Bounds bounds = text.GetComponent<MeshRenderer>().localBounds;
            float scale = Mathf.Min(width / Mathf.Max(.001f, bounds.size.x), height / Mathf.Max(.001f,bounds.size.y));
            text.transform.localScale = Vector3.one * scale;
        }

        private void Barn()
        {
            Vector3 foundation = FarmLandscape.OnGround(FarmPlan.Barn, .14f);
            Transform barn = Group(root, "Timber barn", foundation);
            Color boards = Hex(0x9f664c), posts = Hex(0x694736), floor = Hex(0xa9825b), fittings = Hex(0x535553);
            Color rubble = Hex(0x9b8e76);
            BuildingBox(barn, "Foundation and joists", new Vector3(0,-.17f,0), new Vector3(6.6f,.37f,4.87f),
                rubble, BuildingFinish.Stone, true);

            for (int i = 0; i < 21; i++)
            {
                float x = -3.13f + i*.313f;
                Color tone = Color.Lerp(floor,posts,WheatField.Noise(i,511)*.33f);
                BuildingBox(barn,"Floor board",new Vector3(x,.026f,0),new Vector3(.302f,.04f,4.86f),tone,BuildingFinish.Timber);
            }
            for (int i = 0; i < 29; i++)
            {
                float x = -3.18f + i * .227f;
                Color tone = Color.Lerp(boards,Hex(0xc89166),WheatField.Noise(i,521)*.54f);
                BuildingBox(barn, "Rear siding",new Vector3(x,1.67f,-2.36f),new Vector3(.224f,3.24f,.13f),
                    tone, BuildingFinish.Timber,true);
                if (Mathf.Abs(x) > 1.43f)
                    BuildingBox(barn,"Front siding",new Vector3(x,1.67f,2.38f),new Vector3(.224f,3.24f,.13f),
                        tone,BuildingFinish.Timber,true);
                else
                    BuildingBox(barn,"Siding above doorway",new Vector3(x,2.89f,2.38f),
                        new Vector3(.226f,.82f,.13f),tone,BuildingFinish.Timber,true);
            }
            foreach (int side in new[] {-1,1})
            {
                for (int i = 0; i < 20; i++)
                {
                    float z = -2.29f + i * .241f;
                    Color tone = Color.Lerp(boards,posts,WheatField.Noise(i+side*25,527)*.35f);
                    BuildingBox(barn,"Side siding",new Vector3(side*3.23f,1.65f,z),new Vector3(.15f,3.24f,.236f),
                        tone,BuildingFinish.Timber,true);
                }
                Box(barn,"Corner timber",new Vector3(side*3.21f,1.65f,2.42f),new Vector3(.23f,3.28f,.22f),posts);
                Box(barn,"Door jamb",new Vector3(side*1.41f,1.25f,2.43f),new Vector3(.19f,2.5f,.28f),posts,true);
                Transform hinge = Group(barn,"Open leaf hinge",new Vector3(side*1.35f,0,2.54f));
                hinge.localRotation = Quaternion.Euler(0f, side * 111f, 0f);
                for (int i = 0; i < 7; i++)
                {
                    float x = -side * (.10f + i*.185f);
                    Color tone = Color.Lerp(boards,floor,WheatField.Noise(i+side*10,541)*.47f);
                    BuildingBox(hinge,"Door board",new Vector3(x,1.19f,0),new Vector3(.177f,2.28f,.10f),
                        tone,BuildingFinish.Timber,true);
                }
                foreach (float y in new[] {.35f,2f})
                {
                    Box(hinge,"Iron strap",new Vector3(-side*.29f,y,.065f),new Vector3(.59f,.073f,.032f),fittings);
                    for (int j=0;j<4;j++)
                        Box(hinge,"Strap rivet",new Vector3(-side*(.10f+j*.14f),y,.087f),new Vector3(.024f,.024f,.019f),posts);
                }
                Beam(hinge,"Door brace",new Vector3(-side*.14f,.31f,-.062f),new Vector3(-side*1.16f,2.05f,-.062f),.094f,posts);
                Box(hinge,"Iron pull",new Vector3(-side*1.14f,1.19f,.104f),new Vector3(.046f,.178f,.091f),fittings);
                Window(barn, new Vector3(side*2.35f,1.95f,2.465f),.82f,.74f);
            }
            Box(barn,"Lintel",new Vector3(0,2.51f,2.5f),new Vector3(3.13f,.24f,.25f),posts);
            Roof(barn,7.12f,5.38f,3.34f,1.81f,Hex(0x706057),posts);

            for (int i=0;i<6;i++)
            {
                float z=-2.21f+i*.91f;
                Box(barn,"Tie beam",new Vector3(0,3.16f,z),new Vector3(6.40f,.19f,.16f),posts);
                Beam(barn,"Left rafter",new Vector3(-3.13f,3.18f,z),new Vector3(0,4.96f,z),.16f,posts);
                Beam(barn,"Right rafter",new Vector3(3.13f,3.18f,z),new Vector3(0,4.96f,z),.16f,posts);
            }
            Box(barn,"Loft boards",new Vector3(0,3.18f,-1.23f),new Vector3(6.34f,.13f,2.32f),floor);
            for (int i=0;i<7;i++)
                Box(barn,"Loft ladder step",new Vector3(-2.87f,.30f+i*.36f,-.67f+i*.067f),
                    new Vector3(.62f,.074f,.13f),posts);
            Beam(barn,"Ladder left",new Vector3(-3.2f,.11f,-.79f),new Vector3(-3.2f,3.35f,-.23f),.075f,posts);
            Beam(barn,"Ladder right",new Vector3(-2.54f,.11f,-.79f),new Vector3(-2.54f,3.35f,-.23f),.075f,posts);
            float yardHeight = FarmLandscape.Height(foundation.x,foundation.z+3.98f);
            Vector3 threshold = new Vector3(0,.018f,2.44f), outer = new Vector3(0,yardHeight - foundation.y + .016f,3.98f);
            Transform ramp = BuildingBox(barn,"Worn loading ramp",(threshold+outer)*.5f,
                new Vector3(2.83f,.096f,(outer-threshold).magnitude+.08f),floor,BuildingFinish.Timber,true);
            ramp.localRotation = Quaternion.FromToRotation(Vector3.forward,outer-threshold);
            for (int i=0;i<9;i++)
                Box(ramp,"Ramp slat",new Vector3(-.444f+i*.111f,.509f,0),new Vector3(.011f,.023f,.98f),posts);

            BarnWork(barn, posts, floor);
        }

        private void BarnWork(Transform barn, Color posts, Color floor)
        {
            Vector3 stall=new Vector3(-2.04f,.05f,-.06f);
            BuildingBox(barn,"Wheat pallet",stall+Vector3.up*.053f,new Vector3(1.69f,.10f,1.45f),floor,BuildingFinish.Timber);
            for(int i=0;i<6;i++)
                Box(barn,"Pallet slat",stall+new Vector3(-.69f+i*.273f,.116f,0f),new Vector3(.219f,.065f,1.49f),floor*(.87f+i*.02f));
            foreach(int side in new[]{-1,1})
                Box(barn,"Wheat bin rail",stall+new Vector3(side*.84f,.30f,-.03f),new Vector3(.08f,.36f,1.51f),posts);
            Box(barn,"Wheat bin back rail",stall+new Vector3(0,.30f,-.755f),new Vector3(1.71f,.36f,.076f),posts);
            for (int i=0;i<storedWheat.Length;i++)
            {
                Transform part = Bundle(barn,"Stored wheat");
                part.localPosition = stall + new Vector3(-.55f + i%3*.55f, .22f + i/6 * .16f, -.47f + (i/3%2)*.75f);
                part.localRotation = Quaternion.Euler(73f+(i%3)*8f,27f+i*47f,6f+i*13f);
                part.gameObject.SetActive(false);
                storedWheat[i]=part;
            }
            Action(barn,"Loose wheat storage",stall+new Vector3(0,.36f,.18f),new Vector3(1.76f,.86f,1.71f),FarmAction.Store);

            Transform rack = Group(barn,"Stock rack",new Vector3(.89f,.05f,-1.83f));
            for(int i=0;i<3;i++)
            {
                float x=-.94f+i*.92f;
                Box(rack,"Shelf section",new Vector3(x,.54f,0),new Vector3(.87f,.09f,.76f),floor);
                Box(rack,"Shelf front rail",new Vector3(x,.57f,.37f),new Vector3(.83f,.068f,.047f),posts);
                Box(rack,"Shelf bracket",new Vector3(x-.38f,.34f,.33f),new Vector3(.073f,.67f,.074f),posts);
                stockProps[i] = ParcelModel(rack,(Product)(i+1),$"Visible {(Product)(i+1)} stock");
                stockProps[i].localPosition=new Vector3(x,.78f,.04f);
                var use = Action(rack,"Goods for shipment",new Vector3(x,.79f,.13f),new Vector3(.77f,.56f,.62f),FarmAction.Pack);
                use.Product=(Product)(i+1);
            }

            Transform bench = Group(barn,"Tools and farm ledger",new Vector3(1.97f,0,.79f));
            Box(bench,"Workbench top",new Vector3(0,1.01f,0),new Vector3(1.92f,.12f,.73f),floor);
            for(int side=-1;side<=1;side+=2)
            {
                Box(bench,"Workbench leg",new Vector3(side*.81f,.50f,.26f),new Vector3(.13f,1.02f,.13f),posts);
                Box(bench,"Workbench back leg",new Vector3(side*.81f,.50f,-.26f),new Vector3(.13f,1.02f,.13f),posts);
            }
            Transform accountBook = Group(bench,"Open ledger",new Vector3(-.41f,1.37f,.12f));
            accountBook.localRotation = Quaternion.Euler(18f,-13f,0f);
            Box(accountBook,"Ledger spine",Vector3.zero,new Vector3(1.21f,.83f,.077f),Hex(0x395653));
            Box(accountBook,"Left ledger page",new Vector3(-.286f,0,.041f),new Vector3(.557f,.77f,.024f),Hex(0xe4cf9e));
            Box(accountBook,"Right ledger page",new Vector3(.286f,0,.041f),new Vector3(.557f,.77f,.024f),Hex(0xf3e1b5));
            WorldText(accountBook,"Ledger heading",new Vector3(0,.346f,.062f),"Дневник хозяйства",.96f,.12f,true);
            ledger=WorldText(accountBook,"Account and harvest",new Vector3(0,.172f,.064f),"0 монет",1.01f,.43f);
            twineDisplay=Group(bench,"Twine and bundling station",new Vector3(.50f,1.14f,.22f));
            Transform spool = Primitive(PrimitiveType.Cylinder,twineDisplay,"Twine spool",Vector3.zero,new Vector3(.24f,.073f,.24f),Hex(0xbfa675)).transform;
            for(int i=0;i<6;i++)
                Primitive(PrimitiveType.Cylinder,spool,"Wound cord",new Vector3(0,-.64f+i*.24f,0),
                    new Vector3(1.035f,.055f,1.035f),Hex(i%2==0?0xc7b384:0xac9062));
            Action(twineDisplay,"Work with twine",new Vector3(0,.018f,0),new Vector3(.40f,.26f,.39f),FarmAction.Tie);
            BuildCatalogDesk(barn);

            Transform letter = Group(barn,"David's folded letter",new Vector3(-2.31f,1.61f,2.53f));
            letter.localRotation=Quaternion.Euler(0f,0f,4f);
            foldedLetter=Group(letter,"Folded letter",Vector3.forward*.104f);
            Box(foldedLetter,"Folded paper",Vector3.zero,new Vector3(.32f,.22f,.024f),Hex(0xf4ddae));
            Box(foldedLetter,"Paper crease",new Vector3(0,-.031f,.014f),new Vector3(.288f,.011f,.006f),Hex(0xcbac80));
            WorldText(foldedLetter,"Handwritten address",new Vector3(0,.065f,.018f),"Тебе",.197f,.098f,true);
            openLetter=Group(letter,"Unfolded letter",new Vector3(0,-.24f,.168f));
            Box(openLetter,"Opened paper",Vector3.zero,new Vector3(.98f,1.02f,.016f),Hex(0xf1dfb8));
            Box(openLetter,"Paper fold",new Vector3(0,.052f,.010f),new Vector3(.946f,.007f,.006f),Hex(0xdec89e));
            WorldText(openLetter,"David's handwriting",new Vector3(0,.445f,.013f),
                "Привет!\nРад, что ты приехал. Спасибо, что\nсогласился помочь с уборкой.\nЯ собирался встретить тебя сам,\nда пришлось срочно уехать.\nСерп у двери амбара. Поле увидишь\nсразу за колеёй. Урожай оставляю на тебя.\n\nДядюшка Дэвид\n\nP. S. Не рассиживайся, сезон скоро кончится.\nСвою половину работы я уже сделал - позвал тебя.",
                .864f,.882f,true);
            openLetter.gameObject.SetActive(false);
            Action(letter,"Read the letter",new Vector3(0,-.19f,.161f),new Vector3(.93f,.73f,.18f),FarmAction.Letter);
            MakeCrateLoose(barn,new Vector3(2.72f,.24f,1.59f));
        }

        private void BuildWorkstations(FarmState state)
        {
            Color rough = Hex(0x997651), pale = Hex(0xdbbf89), iron = Hex(0x64675b);
            Transform mill = Group(root,"Grain feed and flour chute",
                FarmLandscape.OnGround(FarmPlan.Mill+new Vector3(-1.05f,0,-3.15f)));
            Box(mill,"Miller's platform",new Vector3(0,.12f,0),new Vector3(.98f,.26f,.73f),rough);
            Transform hopper=Box(mill,"Hopper",new Vector3(0,.92f,0),new Vector3(.78f,.48f,.65f),rough);
            hopper.localRotation=Quaternion.Euler(0,9f,0);
            Box(mill,"Hopper rim",new Vector3(0,1.17f,0),new Vector3(.85f,.12f,.72f),pale);
            Box(mill,"Feed gate",new Vector3(0,.70f,-.35f),new Vector3(.23f,.16f,.12f),iron);
            Action(mill,"Repair or run the mill",new Vector3(0,.89f,-.14f),new Vector3(.90f,.83f,.65f),FarmAction.Mill);

            Transform oven = Group(root,"Bakery oven", FarmLandscape.OnGround(FarmPlan.Bakery+new Vector3(-1.23f,0,-2.75f)));
            Color brick=Hex(0xb37856);
            BuildingBox(oven,"Brick oven base",new Vector3(0,.54f,0),new Vector3(1.29f,1.08f,.66f),brick,BuildingFinish.Stone,true);
            Box(oven,"Iron oven mouth",new Vector3(0,.71f,-.363f),new Vector3(.71f,.42f,.075f),Hex(0x3f4540));
            Box(oven,"Oven handle",new Vector3(0,.79f,-.432f),new Vector3(.25f,.047f,.10f),iron);
            for(int i=0;i<5;i++)
            {
                Transform log = Primitive(PrimitiveType.Cylinder,oven,"Chopped firewood",
                    new Vector3(.88f+(i%2)*.14f,.096f+(i/2)*.135f,-.08f),new Vector3(.147f,.31f,.147f),
                    Hex(i%2==0?0xa58055:0xc2a36d)).transform;
                log.localRotation=Quaternion.Euler(90f,0f,i*13f);
            }
            Action(oven,"Repair or light the oven",new Vector3(0,.73f,-.43f),new Vector3(.91f,.75f,.30f),FarmAction.Oven);

            for (int i=0;i<2;i++)
            {
                Transform seed = Group(root,"Seed crate",FarmLandscape.OnGround(FarmPlan.Barn+new Vector3(-3.95f-i*.89f,0,3.05f)));
                Box(seed,"Seed chest",new Vector3(0,.29f,0),new Vector3(.71f,.58f,.57f),rough,true);
                Box(seed,"Seed chest lid",new Vector3(0,.60f,0),new Vector3(.76f,.065f,.63f),pale);
                Transform tag = Group(seed,"Seed packet tag",new Vector3(0,.39f,.294f));
                Box(tag,"Tied paper",Vector3.zero,new Vector3(.55f,.205f,.009f),pale);
                WorldText(tag,"Seed packet name",new Vector3(0,.073f,.008f),i==0?"Семена\nБлижнее поле":"Семена\nДальнее поле",.46f,.14f,true);
                var action = Action(seed,"Seed chest access",new Vector3(0,.48f,.13f),new Vector3(.73f,.39f,.63f),FarmAction.Replant);
                action.Plot=i;
            }

            Action(Van.Body,"Cargo compartment target",new Vector3(0,1.04f,-2.40f),new Vector3(1.30f,.62f,.53f),FarmAction.Load);
            Action(Van.Body,"Rear door latch target",new Vector3(0,1.65f,-2.43f),new Vector3(1.31f,.60f,.53f),FarmAction.Send);
            foreach (LooseCrop drop in state.drops)
                SpawnCrop(drop,false);
        }

        internal void ChangeLetter()
        {
            letterOpen=!letterOpen;
            foldedLetter.gameObject.SetActive(!letterOpen);
            openLetter.gameObject.SetActive(letterOpen);
        }

        internal void ShowFarmStock(FarmState state,float now,bool update = false)
        {
            int amount=state.Stock(Product.Wheat);
            if (shownWheat!=amount)
            {
                shownWheat=amount;
                float fullness=Mathf.Sqrt(amount)*.57f;
                int visible=Mathf.Min(Mathf.CeilToInt(fullness),storedWheat.Length);
                float layers=Mathf.Lerp(1f,1.14f,Mathf.InverseLerp(690f,4400f,amount));
                for(int i=0;i<storedWheat.Length;i++)
                {
                    storedWheat[i].gameObject.SetActive(i<visible);
                    if (i<visible)
                    {
                        float n=Mathf.Clamp01(fullness-i);
                        storedWheat[i].localScale=Vector3.one*(layers*Mathf.Lerp(.43f,1.26f,Mathf.Sqrt(n)));
                    }
                }
            }
            int products=0;
            for(int i=0;i<stockProps.Length;i++)
                if(state.stock[i+1]>0)
                    products|=1<<i;
            if (shownProducts!=products)
            {
                shownProducts=products;
                for(int i=0;i<stockProps.Length;i++)
                    stockProps[i].gameObject.SetActive((products&(1<<i))!=0);
            }
            if (twineDisplay.gameObject.activeSelf != state.Owns(Purchase.Twine))
                twineDisplay.gameObject.SetActive(state.Owns(Purchase.Twine));
            if (!update && now < ledgerNextUpdate && ledgerState==state.coins)
                return;
            ledgerNextUpdate=now+1.4f;
            ledgerState=state.coins;
            int meadow = FarmState.Collected(state.meadow), ridge = FarmState.Collected(state.ridge);
            if ((long)(meadow + ridge) * 20 >= (state.meadow.Length + state.ridge.Length) * FarmState.CellsPerSite)
                state.progress.Mark(FarmMilestone.Harvested);
            state.CheckPhone(meadow + ridge);
            float lower=100f * meadow / (state.meadow.Length * FarmState.CellsPerSite);
            float upper=100f * ridge / (state.ridge.Length * FarmState.CellsPerSite);
            string shipments = state.delivery.phase == VanPhase.Parked ? "Фургон у двора"
                : state.delivery.phase == VanPhase.Approaching ? "Фургон подъезжает"
                : state.delivery.phase == VanPhase.Leaving || state.delivery.phase == VanPhase.Delivering
                    ? $"В пути  +{state.delivery.Quote} монет" : "Амбар открыт";
            if (state.machine == MachineStage.Ringing)
                shipments = "Звонит телефон у дороги";
            else if (state.machine == MachineStage.Heard)
                shipments = "Ключ под синей коробкой у сарая";
            else if (state.machine == MachineStage.BoxOpened)
                shipments = "Ключ лежит на полке у сарая";
            else if (state.machine == MachineStage.HasKey)
                shipments = "Ключ от сарая найден";
            SetText(ledger,$"Счёт  {state.coins} монет\nБлижнее поле  {lower:0.0}%\nДальнее поле  {upper:0.0}%\n{shipments}",1.02f,.432f);
        }

        internal Transform Bundle(Transform parent,string name)
        {
            Transform item=Group(parent,name,Vector3.zero);
            item.gameObject.AddComponent<MeshFilter>().sharedMesh=looseWheat;
            var renderer=item.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=looseFinish;
            return item;
        }

        internal Transform ParcelModel(Transform parent, Product product, string name)
        {
            if(product==Product.Wheat || product==Product.Bundle)
                return Bundle(parent,name);
            Transform parcel=Group(parent,name,Vector3.zero);
            Color material=product==Product.Flour ? Hex(0xdac7a0) : Hex(0xa57e53);
            if(product==Product.Flour)
            {
                Primitive(PrimitiveType.Capsule,parcel,"Flour sack",Vector3.zero,new Vector3(.34f,.26f,.24f),material);
                Box(parcel,"Blue weave stripe",new Vector3(0,-.037f,-.122f),new Vector3(.18f,.035f,.014f),Hex(0x7d9499));
                Box(parcel,"Folded sack neck",new Vector3(0,.24f,0),new Vector3(.17f,.07f,.13f),material);
            }
            else
            {
                Box(parcel,"Bread tray",new Vector3(0,-.11f,0),new Vector3(.44f,.14f,.37f),material);
                for(int i=0;i<3;i++)
                {
                    Transform loaf=Primitive(PrimitiveType.Sphere,parcel,"Loaf",new Vector3(-.125f+i*.125f,.025f,0),
                        new Vector3(.128f,.16f,.29f),Hex(0xa96a3d)).transform;
                    loaf.localRotation=Quaternion.Euler(0,i*8-10,0);
                    for(int j=0;j<3;j++)
                    {
                        Transform mark=Box(loaf,"Baker's score",new Vector3(0,.476f,-.23f+j*.22f),
                            new Vector3(.44f,.034f,.042f),Hex(0xd79c62));
                        mark.localRotation=Quaternion.Euler(0,18f,0);
                    }
                }
            }
            return parcel;
        }

        internal void SpawnCrop(LooseCrop crop,bool tossed)
        {
            Transform item = ParcelModel(root,crop.product,"Loose farm goods");
            bool wheat = crop.product == Product.Wheat || crop.product == Product.Bundle;
            float scale = wheat ? Mathf.Lerp(.55f,1.20f,Mathf.Sqrt(Mathf.Clamp01(crop.units/96f))) : 1f;
            item.localScale=Vector3.one*scale;
            item.SetPositionAndRotation(crop.position,crop.rotation);
            BoxCollider shape=item.gameObject.AddComponent<BoxCollider>();
            shape.size=wheat ? new Vector3(.34f,.78f,.33f) : new Vector3(.43f,.39f,.33f);
            FarmUse use = item.gameObject.AddComponent<FarmUse>();
            use.Action=FarmAction.Loose;
            use.Body=GiveWeight(item,wheat ? .38f+crop.units*.019f : 2.2f);
            use.Crop=crop;
            looseProps.Add(use);
            if(tossed)
            {
                use.Body.AddForce(item.forward*.52f+Vector3.up*.18f,ForceMode.VelocityChange);
                use.Body.AddTorque(item.right*2.4f+item.up*.65f,ForceMode.VelocityChange);
            }
        }

        internal void CollectCrop(FarmUse use)
        {
            looseProps.Remove(use);
            use.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(use.gameObject);
        }

        internal void SavePositions(FarmState state)
        {
            state.drops.Clear();
            foreach(FarmUse item in looseProps)
            {
                Vector3 p=item.transform.position;
                if(p.y<FarmLandscape.Height(p.x,p.z)-4f)
                    item.transform.position=FarmLandscape.OnGround(p,.75f);
                item.Crop.position=item.transform.position;
                item.Crop.rotation=item.transform.rotation;
                state.drops.Add(item.Crop);
            }
        }

        private void MakeCrateLoose(Transform parent,Vector3 at)
        {
            Transform crate=Group(parent,"Empty transport crate",at);
            Color wood=Hex(0xa9825b), shade=Hex(0x704f37);
            Box(crate,"Crate floor",new Vector3(0,-.19f,0),new Vector3(.53f,.077f,.46f),shade);
            for(int i=0;i<3;i++)
            {
                float y=-.12f+i*.132f;
                foreach(int side in new[]{-1,1})
                {
                    Box(crate,"Side plank",new Vector3(0,y,side*.226f),new Vector3(.55f,.112f,.041f),wood);
                    Box(crate,"End plank",new Vector3(side*.266f,y,0),new Vector3(.041f,.111f,.45f),wood);
                    Box(crate,"Corner cleat",new Vector3(side*.24f,y,side*.212f),new Vector3(.067f,.118f,.066f),shade);
                }
            }
            BoxCollider box=crate.gameObject.AddComponent<BoxCollider>();
            box.size=new Vector3(.57f,.47f,.49f);
            var use=crate.gameObject.AddComponent<FarmUse>();
            use.Action=FarmAction.Drag;
            use.Body=GiveWeight(crate,2.8f);
        }

        private static Rigidbody GiveWeight(Transform item,float mass)
        {
            Rigidbody rigid=item.gameObject.AddComponent<Rigidbody>();
            rigid.mass=mass;
            rigid.linearDamping=.18f;
            rigid.angularDamping=.60f;
            rigid.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            rigid.interpolation=RigidbodyInterpolation.Interpolate;
            return rigid;
        }
    }
}
