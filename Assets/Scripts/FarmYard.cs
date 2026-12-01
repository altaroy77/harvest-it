using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private Mesh looseWheat, droppedWheat;
        private Mesh[] barnWheatLoads;
        private MeshFilter storedWheat;
        private Material looseFinish;
        private readonly Dictionary<Font,Material> lettering = new Dictionary<Font,Material>();
        private readonly List<FarmUse> looseProps = new List<FarmUse>();
        private FarmBox transportCrate;
        private readonly Transform[] stockProps = new Transform[3];
        private Transform foldedLetter, openLetter, twineDisplay;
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
            float width, float height, bool handwriting = false, Font typeface = null)
        {
            Transform anchor = Group(parent, name, at);
            anchor.localRotation = Quaternion.Euler(0, 180f, 0);
            TextMesh text = anchor.gameObject.AddComponent<TextMesh>();
            text.font = typeface != null ? typeface : handwriting ? Resources.Load<Font>("Letters/Caveat") : null;
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<MeshRenderer>().sharedMaterial = WorldInk(text.font);
            text.color = Hex(0x243849);
            text.fontSize = handwriting ? 91 : 76;
            text.characterSize = .1f;
            text.anchor = TextAnchor.UpperCenter;
            text.alignment = TextAlignment.Center;
            text.lineSpacing = 1.16f;
            SetText(text, message, width, height);
            return text;
        }

        private Material WorldInk(Font font)
        {
            if (lettering.TryGetValue(font,out Material material))
                return material;
            if (lettering.Count == 0)
                Font.textureRebuilt += RefreshWorldInk;
            material = new Material(Resources.Load<Shader>("FarmLettering"))
            {
                mainTexture = font.material.mainTexture
            };
            lettering.Add(font,material);
            return material;
        }

        private void RefreshWorldInk(Font font)
        {
            if (lettering.TryGetValue(font,out Material material))
                material.mainTexture = font.material.mainTexture;
        }

        internal void DisposeLettering()
        {
            Font.textureRebuilt -= RefreshWorldInk;
            foreach (Material material in lettering.Values)
                UnityEngine.Object.Destroy(material);
        }

        private static void SetText(TextMesh text, string value, float width, float height)
        {
            text.text = value;
            text.transform.localScale = Vector3.one;
            Bounds bounds = text.GetComponent<MeshRenderer>().localBounds;
            float scale = Mathf.Min(width / Mathf.Max(.001f, bounds.size.x), height / Mathf.Max(.001f,bounds.size.y));
            text.transform.localScale = Vector3.one * scale;
        }

        private void BarnWork(Transform barn, Color posts, Color floor)
        {
            Vector3 stall=new Vector3(-8.04f,FarmPlan.BarnFloor,-1.15f);
            BuildingBox(barn,"Wheat pallet",stall+Vector3.up*.053f,new Vector3(1.69f,.10f,1.45f),floor,BuildingFinish.Timber);
            for(int i=0;i<6;i++)
                Box(barn,"Pallet slat",stall+new Vector3(-.69f+i*.273f,.116f,0f),new Vector3(.219f,.065f,1.49f),floor*(.87f+i*.02f));
            foreach(int side in new[]{-1,1})
                Box(barn,"Wheat bin rail",stall+new Vector3(side*.84f,.30f,-.03f),new Vector3(.08f,.36f,1.51f),posts);
            Box(barn,"Wheat bin back rail",stall+new Vector3(0,.30f,-.755f),new Vector3(1.71f,.36f,.076f),posts);
            barnWheatLoads = canopy.BarnLoads();
            Transform grainPile = WheatProp(barn,"Barn wheat pile",barnWheatLoads[0]);
            grainPile.localPosition = stall+Vector3.up*.152f;
            storedWheat = grainPile.GetComponent<MeshFilter>();
            grainPile.gameObject.SetActive(false);
            Action(barn,"Loose wheat storage",stall+new Vector3(0,.36f,.18f),new Vector3(1.76f,.86f,1.71f),FarmAction.Store);

            Transform rack = Group(barn,"Stock rack",new Vector3(.89f,FarmPlan.BarnFloor,-4.04f));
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

            Transform letter = Group(barn,"David's folded letter",new Vector3(FarmPlan.BarnLetterX,1.61f,FarmPlan.BarnFront+.24f));
            letter.localRotation=Quaternion.Euler(0f,0f,4f);
            foldedLetter=Group(letter,"Folded letter",Vector3.forward*.104f);
            Box(foldedLetter,"Folded paper",Vector3.zero,new Vector3(.32f,.22f,.024f),Hex(0xf4ddae));
            Box(foldedLetter,"Paper crease",new Vector3(0,-.031f,.014f),new Vector3(.288f,.011f,.006f),Hex(0xcbac80));
            WorldText(foldedLetter,"Handwritten address",new Vector3(0,.065f,.018f),"Тебе",.197f,.098f,true);
            openLetter=Group(letter,"Unfolded letter",new Vector3(0,-.24f,.168f));
            Box(openLetter,"Opened paper",Vector3.zero,new Vector3(.98f,1.02f,.016f),Hex(0xf1dfb8));
            Box(openLetter,"Paper fold",new Vector3(0,.052f,.010f),new Vector3(.946f,.007f,.006f),Hex(0xdec89e));
            WorldText(openLetter,"David's handwriting",new Vector3(0,.445f,.013f),
                "Привет!\nРад, что ты приехал. Спасибо, что\nсогласился помочь с уборкой.\nЯ собирался встретить тебя сам,\nда пришлось срочно уехать.\nСерп у двери амбара. Поле сразу за колеёй.\nКаталог и тетрадь оставил в мастерской.\nУрожай оставляю на тебя.\n\nДядюшка Дэвид\n\nP. S. Не рассиживайся, сезон скоро кончится.\nСвою половину работы я уже сделал - позвал тебя.",
                .864f,.882f,true);
            openLetter.gameObject.SetActive(false);
            Action(letter,"Read the letter",new Vector3(0,-.19f,.161f),new Vector3(.93f,.73f,.18f),FarmAction.Letter);
            MakeCrateLoose(barn,new Vector3(2.44f,FarmPlan.BarnFloor+.24f,1.69f));
        }

        private void BuildWorkstations(FarmState state)
        {
            Transform mill = Group(root,"Grain feed and flour chute",
                FarmLandscape.OnGround(FarmPlan.Mill+new Vector3(3.22f,0,-1.91f)));
            BuildMillGrainFeed(mill);
            Action(mill,"Repair or run the mill",new Vector3(0,.89f,-.14f),new Vector3(.90f,.83f,.65f),FarmAction.Mill);
            millShelter = BuildMillShelter(mill);

            BuildBreadOven();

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
                storedWheat.gameObject.SetActive(amount>0);
                if (amount>0)
                {
                    int level = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(amount)*.37f),1,barnWheatLoads.Length);
                    storedWheat.sharedMesh = barnWheatLoads[level-1];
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
            if (!update && now < ledgerNextUpdate && ledgerState==state.coins)
                return;
            ledgerNextUpdate=now+1.4f;
            ledgerState=state.coins;
            int meadow = FarmState.Collected(state.meadow), ridge = FarmState.Collected(state.ridge);
            int collected = meadow + ridge;
            int total = (state.meadow.Length + state.ridge.Length) * FarmState.CellsPerSite;
            if (20L * collected >= total)
                state.progress.Mark(FarmMilestone.Harvested);
            if (2L * collected >= total)
                state.progress.Mark(FarmMilestone.HalfHarvested);
            state.CheckPhone(collected);
            float lower=100f * meadow / (state.meadow.Length * FarmState.CellsPerSite);
            float upper=100f * ridge / (state.ridge.Length * FarmState.CellsPerSite);
            string shipments = state.delivery.phase == VanPhase.Parked ? "Фургон у двора"
                : state.delivery.phase == VanPhase.Approaching ? "Фургон подъезжает"
                : state.delivery.phase == VanPhase.Leaving || state.delivery.phase == VanPhase.Delivering
                    ? $"В пути  +{state.delivery.Quote} монет" : "Амбар открыт";
            RefreshFarmHub(state,lower,upper,shipments);
        }

        internal Transform Bundle(Transform parent,string name) => WheatProp(parent,name,looseWheat);

        internal Transform LaidWheat(Transform parent,string name,int variety) => WheatProp(parent,name,canopy.Fallen(2,variety));

        private Transform WheatProp(Transform parent,string name,Mesh mesh)
        {
            Transform item=Group(parent,name,Vector3.zero);
            item.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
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
            bool looseGrain = crop.product == Product.Wheat;
            bool wheat = looseGrain || crop.product == Product.Bundle;
            Transform item = looseGrain ? WheatProp(root,"Dropped wheat stalks",droppedWheat) : ParcelModel(root,crop.product,"Loose farm goods");
            item.localScale=Vector3.one*LooseCropScale(crop);
            Quaternion rotation = !tossed && looseGrain ? Quaternion.Euler(0,crop.rotation.eulerAngles.y,0) : crop.rotation;
            item.SetPositionAndRotation(crop.position,rotation);
            BoxCollider shape=item.gameObject.AddComponent<BoxCollider>();
            if (looseGrain)
            {
                Bounds bounds = droppedWheat.bounds;
                float height = Mathf.Max(bounds.size.y,.072f);
                shape.center = new Vector3(bounds.center.x,bounds.min.y+height*.5f,bounds.center.z);
                shape.size = new Vector3(bounds.size.x*.90f,height,bounds.size.z*.90f);
            }
            else
                shape.size=wheat ? new Vector3(.34f,.78f,.33f) : new Vector3(.43f,.39f,.33f);
            if (!tossed && TryBarnSupport(crop.position,out float floor))
            {
                float clearance = looseGrain ? .014f : .5f * Vector3.Scale(shape.size,item.localScale).magnitude;
                item.position = new Vector3(crop.position.x, Mathf.Max(crop.position.y, floor + clearance), crop.position.z);
            }
            FarmUse use = item.gameObject.AddComponent<FarmUse>();
            use.Action=FarmAction.Loose;
            use.Body=GiveWeight(item,wheat ? .38f+crop.units*.019f : 2.2f);
            use.Crop=crop;
            looseProps.Add(use);
            if(tossed)
            {
                use.Body.AddForce(item.forward*.52f+Vector3.up*.18f,ForceMode.VelocityChange);
                use.Body.AddTorque(item.right*(looseGrain?.75f:2.4f)+item.up*.65f,ForceMode.VelocityChange);
            }
        }

        internal Vector3 DropClearance(LooseCrop crop)
        {
            if (crop.product != Product.Wheat)
                return crop.product == Product.Bundle ? new Vector3(.26f,.49f,.26f) : new Vector3(.24f,.27f,.23f);
            Bounds bounds = droppedWheat.bounds;
            Vector3 center = bounds.center;
            return (bounds.extents+new Vector3(Mathf.Abs(center.x),.08f,Mathf.Abs(center.z)))*LooseCropScale(crop);
        }

        internal static float LooseCropScale(LooseCrop crop)
        {
            if (crop.product != Product.Wheat && crop.product != Product.Bundle)
                return 1f;
            float full = crop.product == Product.Wheat ? FarmState.MaxHandCapacity : 96f;
            return Mathf.Lerp(.55f,1.20f,Mathf.Sqrt(Mathf.Clamp01(crop.units/full)));
        }

        internal void CollectCrop(FarmUse use)
        {
            looseProps.Remove(use);
            use.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(use.gameObject);
        }

        internal void SavePositions(FarmState state)
        {
            if (Wheelbarrow != null)
                state.wheelbarrowPose=Wheelbarrow.ParkedPose();
            if (state.heldBox != HandBox.Crate)
                state.cratePose = transportCrate.CapturePose();
            if (state.scytheDelivery == ScytheDelivery.AtDoor && state.heldBox != HandBox.ScytheParcel)
                state.parcelPose = SupplyRun.Parcel.CapturePose();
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
            transportCrate=new FarmBox(GiveWeight(crate,2.8f),box,HandBox.Crate);
        }

        internal FarmBox HeldBox(HandBox kind) => kind == HandBox.Crate ? transportCrate : SupplyRun.Parcel;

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
