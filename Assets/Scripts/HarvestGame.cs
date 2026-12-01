using UnityEngine;

namespace WheatHarvest
{
    public sealed partial class HarvestGame : MonoBehaviour
    {
        private FarmSave save;
        private FarmState farm;
        private FarmWorld world;
        private FarmSound sound;
        private HarvestTool handTool;
        private FarmHud hud;
        private CharacterController player;
        private Camera view;
        private Rigidbody dragged;
        private float yaw, pitch, vertical, cutAgain, gatherAgain, tieAgain, footstepsAgain, saveAgain;
        private bool paused, muted, saveFailed;
        private HarvestStroke swing;
        private FarmUse target;
        private string prompt;
        private readonly RaycastHit[] hits = new RaycastHit[24];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartGame()
        {
            if (FindFirstObjectByType<HarvestGame>() == null)
                new GameObject("Harvest It").AddComponent<HarvestGame>();
        }

        private void Awake()
        {
            QualitySettings.vSyncCount = 1;
            QualitySettings.antiAliasing = 4;
            Application.targetFrameRate = 60;
            Application.runInBackground = false;
            save = new FarmSave(FarmSave.DefaultDirectory);
            farm = save.Load();
            saveFailed = !save.CanWrite;
            Vector3 position = new Vector3(farm.x,0f,farm.z);
            world = new FarmWorld(farm);
            position = world.FarmSpawn(farm.hasPosition && FarmPlan.Playable(position) ? position : FarmWorld.Spawn,
                farm.hasPosition && farm.onBarnLoft);
            var actor = new GameObject("Player");
            player = actor.AddComponent<CharacterController>();
            player.height = 1.71f;
            player.radius = .29f;
            player.center = Vector3.up*.856f;
            player.stepOffset = .31f;
            player.minMoveDistance = 0f;
            actor.AddComponent<FarmBodyContacts>();
            actor.transform.position = position;
            yaw = farm.hasPosition && float.IsFinite(farm.yaw) ? farm.yaw : 183f;
            pitch = farm.hasPosition && float.IsFinite(farm.pitch) ? Mathf.Clamp(farm.pitch,-74f,77f) : 1f;
            var eye = new GameObject("First-person camera") { tag = "MainCamera" };
            eye.transform.SetParent(actor.transform,false);
            eye.transform.localPosition = Vector3.up*1.59f;
            view = eye.AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.Skybox;
            view.fieldOfView = 57;
            view.nearClipPlane = .052f;
            view.farClipPlane = 1780;
            view.allowHDR = false;
            eye.AddComponent<AudioListener>();
            Aim();
            handTool = new HarvestTool(view,world);
            handTool.Equip(farm.tool);
            if (farm.heldBox != HandBox.None)
                handTool.HoldBox(world.HeldBox(farm.heldBox));
            sound = new FarmSound(eye.transform);
            sound.AttachVan(world.Van.Body);
            muted = PlayerPrefs.GetInt("Muted",0) != 0;
            sound.SetMuted(muted);
            hud = new FarmHud();
            SetUpFarmStories();
            world.ShowFarmStock(farm,0f,true);
            BeginProfileSetup();
            saveAgain = Time.unscaledTime + 4f;
        }

        private void Update()
        {
            if (creatingProfile)
                return;
            float now = Time.unscaledTime, delta = Time.deltaTime;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (LetterInHands && !paused)
                    ReturnHeldLetter();
                else if (CurrentBook.Open && !paused)
                    CloseFarmBook();
                else
                    SetPause(!paused);
            }
            if (paused)
                return;

            world.Tick(farm,now,delta);
            TickDelivery(delta);
            if(RunFarmStories(now,delta))
            {
                if(now>=saveAgain)
                    Save();
                return;
            }
            if (LetterInHands)
            {
                TickHeldLetter(delta);
                if (now >= saveAgain)
                    Save();
                return;
            }
            Vector3 position=player.transform.position;
            sound.UpdateAmbience(position,world.HasStandingWheat(position),now,delta);
            if (world.Wheelbarrow?.Pushing==true)
            {
                UpdateWheelbarrow(now,delta);
                return;
            }
            yaw = Mathf.Repeat(yaw + Input.GetAxisRaw("Mouse X")*2.3f + 180f,360f)-180f;
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y")*2.12f,-74f,77f);
            Aim();
            if (climbing)
            {
                UpdateLadder(now,delta);
                return;
            }
            bool walking = Move(delta);
            if (walking && now >= footstepsAgain)
            {
                bool running=Input.GetKey(KeyCode.LeftShift);
                sound.Step(position,running);
                footstepsAgain=now+(running?.34f:.46f);
            }

            if (Input.GetKeyDown(KeyCode.Alpha1))
                SetTool(0);
            if (Input.GetKeyDown(KeyCode.Alpha2) && farm.Owns(Purchase.Scythe))
                SetTool(1);

            target=FindTarget();
            string use=Hint(target);
            Vector3 ground=PickStalks();
            bool gather=use==null && dragged==null && world.CanGather(ground);
            prompt=dragged!=null?"F  Отпустить":gather?"E  Подобрать пшеницу":use;
            if (Input.GetKeyDown(KeyCode.F))
            {
                if (dragged != null)
                    dragged=null;
                else if(target!=null && target.Action==FarmAction.Wheelbarrow && TryStartWheelbarrow())
                    return;
                else if(target!=null && target.Body!=null)
                    BeginDrag(target.Body);
            }
            if (Input.GetKeyDown(KeyCode.G))
                Drop();
            if (Input.GetKeyDown(KeyCode.E) && farm.heldBox==HandBox.ScytheParcel)
                UnpackHandParcel();
            else if (dragged==null && Input.GetKeyDown(KeyCode.E) && use!=null && use!=ClearHandsHint)
            {
                Interact(target);
                if(AnsweringPhone || CurrentBook.HasCamera || climbing || LetterInHands)
                    return;
            }
            else if (target!=null && target.Action==FarmAction.Tie && use!=null && dragged==null
                && Input.GetKey(KeyCode.E) && now>=tieAgain)
                Interact(target);
            else if (gather && Input.GetKey(KeyCode.E) && now >= gatherAgain)
            {
                gatherAgain=now+.34f;
                GatherCrop(ground);
            }

            if (handTool.Pose(now,delta,walking,player.transform.InverseTransformDirection(player.velocity),player.isGrounded))
            {
                int count=world.Cut(swing);
                if(count>0)
                    sound.Cut(farm.tool==1,count);
            }
            if (dragged==null && Input.GetMouseButton(0) && now>=cutAgain)
                StartStroke(now);

            handTool.ShowCargo(farm,now,delta,walking);
            if(now>=saveAgain)
                Save();
        }

        private bool Move(float delta)
        {
            int side=Held(KeyCode.D,KeyCode.RightArrow)-Held(KeyCode.A,KeyCode.LeftArrow);
            int ahead=Held(KeyCode.W,KeyCode.UpArrow)-Held(KeyCode.S,KeyCode.DownArrow);
            Vector3 motion=player.transform.TransformDirection(Vector3.ClampMagnitude(new Vector3(side,0,ahead),1f));
            float speed=Input.GetKey(KeyCode.LeftShift) && dragged==null?5.35f:3.75f;
            bool jump=Input.GetKeyDown(KeyCode.Space);
            return MoveBody(motion*speed,jump,delta);
        }

        private bool MoveBody(Vector3 motion,bool jump,float delta)
        {
            if(!FarmPlan.Playable(player.transform.position+motion*delta))
                motion=Vector3.zero;
            if(player.isGrounded)
            {
                vertical=-2.2f;
                if(jump)
                    vertical=5.45f;
            }
            vertical=Mathf.Max(-30f,vertical-17.8f*delta);
            bool falling=!player.isGrounded && vertical< -3.1f;
            CollisionFlags hit=player.Move((motion+Vector3.up*vertical)*delta);
            if((hit&CollisionFlags.Above)!=0 && vertical>0f)
                vertical=0f;
            if(falling && (hit&CollisionFlags.Below)!=0)
            {
                sound.Land(player.transform.position);
                footstepsAgain=Time.unscaledTime+.26f;
            }
            return (hit&CollisionFlags.Below)!=0 && motion.sqrMagnitude>.45f
                && new Vector2(player.velocity.x,player.velocity.z).sqrMagnitude>.45f;
        }

        private void FixedUpdate()
        {
            if(paused || dragged==null)
                return;
            Vector3 eye=view.transform.position;
            if((dragged.position-eye).sqrMagnitude>4f*4f)
            {
                dragged=null;
                return;
            }
            Vector3 reach=Quaternion.Euler(Mathf.Clamp(pitch,-40f,26f),yaw,0f)*Vector3.forward;
            Vector3 offset=reach*1.54f-Vector3.up*.18f;
            float distance=offset.magnitude;
            Vector3 direction=offset/distance;
            int collisionCount=Physics.SphereCastNonAlloc(eye,.19f,direction,hits,distance,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for(int i=0;i<collisionCount;i++)
                if(hits[i].rigidbody!=dragged && hits[i].collider!=player)
                    distance=Mathf.Min(distance,Mathf.Max(.42f,hits[i].distance-.18f));
            Vector3 destination=eye+direction*distance;
            Vector3 pull=(destination-dragged.worldCenterOfMass)*27f-dragged.linearVelocity*7f+Vector3.up*9.81f;
            dragged.AddForce(Vector3.ClampMagnitude(pull,38f),ForceMode.Acceleration);
        }

        private void Aim()
        {
            player.transform.rotation=Quaternion.Euler(0,yaw,0);
            view.transform.localRotation=Quaternion.Euler(pitch,0,0);
        }

        private static int Held(KeyCode main,KeyCode alternate) =>
            Input.GetKey(main)||Input.GetKey(alternate)?1:0;

        private FarmUse FindTarget()
        {
            int count=Physics.RaycastNonAlloc(new Ray(view.transform.position,view.transform.forward),hits,3.8f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
            float obstacle=float.PositiveInfinity, closest=float.PositiveInfinity;
            FarmUse found=null;
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];
                FarmUse candidate=hit.collider.GetComponent<FarmUse>();
                if(candidate==null)
                {
                    if(!hit.collider.isTrigger && hit.collider!=player)
                        obstacle=Mathf.Min(obstacle,hit.distance);
                    continue;
                }
                if(hit.distance<closest && Hint(candidate)!=null)
                {
                    closest=hit.distance;
                    found=candidate;
                }
            }
            return closest<=obstacle+.073f ? found : null;
        }

        private Vector3 PickStalks()
        {
            Vector3 origin=view.transform.position;
            Vector3 forward=view.transform.forward;
            if(forward.y<-.12f && Physics.Raycast(origin,forward,out var hit,2.85f,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && hit.collider is MeshCollider)
                return hit.point;
            float depth=-forward.y;
            float reach=depth>.22f ? Mathf.Clamp(1.40f*Mathf.Sqrt(1f-depth*depth)/depth,.35f,1.55f):1.24f;
            return player.transform.position+player.transform.forward*reach;
        }

        private void StartStroke(float now)
        {
            if(farm.tool==FarmState.Stowed)
                return;
            bool scythe=farm.tool==1;
            float period=scythe?.70f:.52f;
            cutAgain=now+period;
            handTool.Swing(period*.98f);
            swing=new HarvestStroke(player.transform.position,player.transform.forward,scythe);
        }

        private string Hint(FarmUse use)
        {
            if(use==null)
                return null;
            return use.Action switch
            {
                FarmAction.BarnGate when BarnGateLeaf.WithinReach(view.transform.position,use.transform.position) =>
                    farm.CanPickUp ? use.Gate.Hint : ClearHandsHint,
                FarmAction.BarnGate => "Подойти к ручке",
                FarmAction.Letter when world.CanReachLetter(view.transform.position) => farm.CanPickUp?"E  Взять письмо":ClearHandsHint,
                FarmAction.Letter => "Подойти к письму",
                FarmAction.Store => farm.carried>0?"E  Выложить пшеницу"
                    : farm.packed>0 && farm.packedProduct==Product.Wheat?"E  Вернуть пшеницу"
                    : farm.CanPickUp && farm.Stock(Product.Wheat)>0?"E  Взять пшеницу для продажи":null,
                FarmAction.Pack => farm.packed>0 && farm.packedProduct==use.Product?"E  Вернуть на полку"
                    : farm.CanPickUp && farm.Stock(use.Product)>0?"E  Взять с полки":null,
                FarmAction.Tie => farm.CanPickUp && farm.Owns(Purchase.Twine)
                    ? farm.Stock(Product.Wheat)>=6*FarmState.CellsPerSite?"E  Связать сноп":null
                    : null,
                FarmAction.Mill => farm.Owns(Purchase.Mill)
                    ? farm.Stock(Product.Wheat)>=4*FarmState.CellsPerSite?"E  Смолоть партию":null
                    : farm.coins>=FarmState.Cost(Purchase.Mill)?"E  Починить мельницу · 140 монет":null,
                FarmAction.Oven => farm.Owns(Purchase.Bakery) ? farm.Stock(Product.Flour)>0?"E  Испечь хлеб":null
                    : farm.Owns(Purchase.Mill) && farm.coins>=FarmState.Cost(Purchase.Bakery)
                        ?"E  Починить печь · 255 монет":null,
                FarmAction.Load => farm.delivery.phase==VanPhase.Parked && world.Van.RearOpen && farm.packed>0
                    && farm.delivery.Units+(farm.packedProduct==Product.Wheat?1:FarmState.CellsPerSite)<=FarmDelivery.Capacity
                        ?"E  Положить груз в кузов":null,
                FarmAction.Send => farm.delivery.phase==VanPhase.Parked && world.Van.RearOpen && farm.delivery.Units>0 && farm.CanPickUp
                    ?"E  Закрыть двери и отправить":null,
                FarmAction.LoadingShelf => CanReachLoadingShelf(use.transform) ? "E  Поставить ящик" : null,
                FarmAction.Loose => CanTakeLoose(use.Crop)
                    ? (farm.CanPickUp ? "E  Подобрать    F  Потянуть" : "E  Подобрать")
                    : farm.CanPickUp ? "F  Потянуть" : ClearHandsHint,
                FarmAction.Crate => BoxHint(use),
                FarmAction.Wheelbarrow => WheelbarrowHint(),
                FarmAction.Ladder when world.LoftLadder.CanReach(player.transform.position) => farm.CanPickUp
                    ? "E  Взяться за лестницу" : ClearHandsHint,
                FarmAction.Parcel when farm.scytheDelivery==ScytheDelivery.AtDoor => BoxHint(use),
                _ => StoryHint(use.Action)
            };
        }

        private void Interact(FarmUse use)
        {
            switch(use.Action)
            {
                case FarmAction.BarnGate:
                    if (farm.CanPickUp && BarnGateLeaf.WithinReach(view.transform.position,use.transform.position))
                    {
                        StowTool();
                        use.Gate.Toggle();
                    }
                    return;
                case FarmAction.Ladder:
                    GrabLoftLadder();
                    return;
                case FarmAction.Letter:
                    BeginLetterReading();
                    return;
                case FarmAction.Store:
                    if(farm.carried>0)
                        farm.Unload();
                    else if(farm.packed>0)
                        farm.Unpack();
                    else if(farm.Pack(Product.Wheat))
                        SyncHandTool();
                    sound.Store(true);
                    break;
                case FarmAction.Pack:
                    if(farm.packed>0)
                        farm.Unpack();
                    else if(farm.Pack(use.Product))
                        SyncHandTool();
                    sound.Store(use.Product==Product.Bundle);
                    break;
                case FarmAction.Tie:
                    if(!farm.CanPickUp || Time.unscaledTime<tieAgain || !Produce(Product.Bundle))
                        return;
                    StowTool();
                    tieAgain=Time.unscaledTime+farm.progress.TieInterval;
                    break;
                case FarmAction.Mill:
                    if(farm.Owns(Purchase.Mill)) Produce(Product.Flour);
                    else Buy(Purchase.Mill);
                    break;
                case FarmAction.Oven:
                    if(farm.Owns(Purchase.Bakery)) Produce(Product.Bread);
                    else Buy(Purchase.Bakery);
                    break;
                case FarmAction.Load:
                    if (!world.Van.RearOpen)
                        return;
                    bool wheat=farm.packedProduct==Product.Wheat || farm.packedProduct==Product.Bundle;
                    if(farm.delivery.LoadPacked(farm)>0)
                    {
                        world.Van.Sync(farm.delivery,0f);
                        sound.LoadVan(wheat);
                    }
                    break;
                case FarmAction.Send:
                    if(!farm.CanPickUp || !world.Van.RearOpen || !farm.delivery.Send())
                        return;
                    StowTool();
                    break;
                case FarmAction.Loose:
                    TakeCrop(use);
                    break;
                case FarmAction.Wheelbarrow:
                    if (farm.LoadWheelbarrow()==0)
                        return;
                    sound.Store(true);
                    break;
                case FarmAction.Crate:
                case FarmAction.Parcel:
                    if(!TakeBox(use.Box))
                        return;
                    break;
                case FarmAction.LoadingShelf:
                    if (!SetCrateOnLoadingShelf(use.transform))
                        return;
                    break;
                default:
                    if(!UseStory(use.Action))
                        return;
                    break;
            }
            world.ShowFarmStock(farm,Time.unscaledTime,true);
            Save();
        }

        private void TickDelivery(float delta)
        {
            VanPhase before=farm.delivery.phase;
            float elapsed=farm.delivery.seconds;
            bool advancing = world.Van.CanAdvance(farm.delivery,delta);
            int payment = advancing ? farm.delivery.Tick(farm,delta,world.SupplyRun.OnRoad) : 0;
            world.Van.Sync(farm.delivery,advancing ? delta : 0f);
            sound.Truck(advancing && world.Van.Moving,world.Van.Pace,delta);
            if(before==VanPhase.Leaving && elapsed<DeliveryVan.DoorTime
                && (farm.delivery.phase!=before || farm.delivery.seconds>=DeliveryVan.DoorTime))
                sound.CloseVan();
            if(payment>0)
                sound.Coins();
            if(before!=farm.delivery.phase)
            {
                world.ShowFarmStock(farm,Time.unscaledTime,true);
                Save();
            }
        }

        private bool Buy(Purchase purchase)
        {
            if(!farm.Buy(purchase))
                return false;
            world.Renew(farm);
            sound.Unlock();
            return true;
        }

        private bool Produce(Product product)
        {
            if(farm.Produce(product,false)<=0)
                return false;
            sound.Store(product==Product.Bundle);
            return true;
        }

        internal void SetPause(bool pause)
        {
            paused=pause;
            Time.timeScale=pause?0f:1f;
            sound.SetPaused(pause);
            PauseFarmStories(pause);
            CaptureCursor(!pause && !CurrentBook.Open);
            if(pause)
            {
                handTool.CancelSwing();
                Save();
            }
        }

        internal void Mute()
        {
            muted=!muted;
            sound.SetMuted(muted);
            MuteFarmStories(muted);
            PlayerPrefs.SetInt("Muted",muted?1:0);
            PlayerPrefs.Save();
        }

        private static void CaptureCursor(bool capture)
        {
            Cursor.lockState=capture?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!capture;
        }

        private void Save()
        {
            Vector3 position=driving ? world.Tractor.ExitPoint
                : climbing ? (player.transform.position.y >= world.LoftLadder.MidHeight
                    ? world.LoftLadder.Upper : world.LoftLadder.Lower)
                : player.transform.position;
            farm.hasPosition=true;
            farm.onBarnLoft=!driving && world.IsOnLoft(position);
            farm.x=position.x;
            farm.z=position.z;
            farm.yaw=yaw;
            farm.pitch=pitch;
            world.Tractor.SavePosition(farm);
            world.SavePositions(farm);
            saveFailed=!save.Write(farm);
            saveAgain=Time.unscaledTime+4f;
        }

        private void OnApplicationFocus(bool focused)
        {
            if(!focused && player!=null && sound!=null && !paused && !creatingProfile)
                SetPause(true);
        }

        private void OnApplicationQuit()
        {
            if(player!=null && !creatingProfile)
                Save();
            save?.Dispose();
        }

        private void LateUpdate()
        {
            if(view==null)
                return;
            if(farm.heldBox==HandBox.Crate)
                handTool.KeepCrateLevel();
            world.PrepareCrops(view);
        }

        private void OnDestroy()
        {
            if(paused)
                Time.timeScale=1f;
            world?.DisposeCrops();
            world?.DisposeLettering();
            world?.DisposeBookMaterials();
            world?.Handset?.Dispose();
            save?.Dispose();
        }

        private void OnGUI()
        {
            if(hud==null)
                return;
            if(creatingProfile)
            {
                if(hud.DrawProfile(ref profileNameDraft,ref focusProfileName))
                    FinishProfileSetup(profileNameDraft);
                return;
            }
            if(!paused && LetterInHands)
            {
                if(LetterReadyToRead)
                    hud.DrawLetterControls();
                return;
            }
            if(!paused && CurrentBook.HasCamera)
            {
                Color original=GUI.color;
                float fade=CurrentBook.InkOpacity;
                if(fade>0f)
                {
                    GUI.color=new Color(original.r,original.g,original.b,original.a*fade);
                    if(notebook.View.HasCamera)
                        notebook.Draw(this,view,farm);
                    else
                        catalog.Draw(this,view,farm);
                    GUI.color=original;
                }
                return;
            }
            string hint=ReticleHint(Time.unscaledTime,out bool showDrop);
            hud.Draw(this,farm,paused,muted,!driving && !AnsweringPhone,saveFailed,hint,showDrop);
            if(!paused)
                DrawDialogue(phone.Caption);
        }
    }
}
