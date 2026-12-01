using UnityEngine;

namespace WheatHarvest
{
    public sealed partial class HarvestGame
    {
        private FarmPhone phone;
        private FarmCatalog catalog;
        private FarmNotebook notebook;
        private FarmBookView CurrentBook => notebook.View.HasCamera ? notebook.View : catalog.View;
        private bool driving;
        private GUIStyle dialogueText, dialogueSpeaker;
        private AudioSource tractorEngine;

        private void SetUpFarmStories()
        {
            phone=new FarmPhone(view.transform,world.PhoneMount,world.PhoneLamp,farm);
            catalog=new FarmCatalog(world.CatalogBook);
            notebook=new FarmNotebook(world.NotebookBook);
            tractorEngine=world.Tractor.Body.gameObject.AddComponent<AudioSource>();
            tractorEngine.clip=Resources.Load<AudioClip>("FarmAudio/Engine");
            tractorEngine.loop=true;
            tractorEngine.playOnAwake=false;
            tractorEngine.dopplerLevel=0f;
            tractorEngine.spatialBlend=.8f;
            tractorEngine.volume=.28f;
            tractorEngine.pitch=.78f;
            MuteFarmStories(muted);
        }

        private void MuteFarmStories(bool value)
        {
            phone.Mute(value);
            world.SupplyRun.Mute(value);
            tractorEngine.mute=value;
        }

        private void PauseFarmStories(bool pause)
        {
            phone.Pause(pause);
            world.SupplyRun.Pause(pause);
            if(pause) tractorEngine.Pause(); else tractorEngine.UnPause();
        }

        private bool RunFarmStories(float now,float delta)
        {
            MachineStage before=farm.machine;
            world.ShowFarmStock(farm,now);
            bool delivery=world.SupplyRun.Tick(farm,delta);
            world.ShowWorkshop(farm,delta);
            bool callCompleted=phone.Tick(Time.unscaledDeltaTime);
            if(before!=farm.machine || delivery)
                Save();
            if(AnsweringPhone)
            {
                TickPhoneAnswer(now,delta,callCompleted,Input.GetKeyDown(KeyCode.E));
                return true;
            }
            FarmBookView book=CurrentBook;
            if(book.HasCamera)
            {
                book.MoveCamera(view,delta);
                if(!book.HasCamera)
                {
                    view.transform.localPosition=Vector3.up*1.59f;
                    Aim();
                    handTool.ShowOverlay(true);
                }
                return true;
            }
            if(driving)
            {
                DriveTractor(delta);
                return true;
            }
            return false;
        }

        private string StoryHint(FarmAction action) => action switch
        {
            FarmAction.Phone when CanReachPhone => farm.CanPickUp ? "E  Взять трубку" : ClearHandsHint,
            FarmAction.Catalog => "E  Открыть каталог",
            FarmAction.Notebook => "E  Открыть тетрадь мастера",
            FarmAction.Hideaway when farm.machine == MachineStage.Heard => farm.CanPickUp ? "E  Приподнять коробку" : ClearHandsHint,
            FarmAction.Hideaway when farm.machine == MachineStage.BoxOpened => farm.CanPickUp ? "E  Взять ключ" : ClearHandsHint,
            FarmAction.Shed when farm.machine != MachineStage.Owned => farm.machine == MachineStage.HasKey
                ? "E  Отпереть сарай" : "Заперто",
            FarmAction.Tractor when farm.machine == MachineStage.Owned => farm.CanPickUp ? "E  Сесть за руль" : ClearHandsHint,
            _ => null
        };

        private bool UseStory(FarmAction action)
        {
            switch(action)
            {
                case FarmAction.Phone:
                    if(farm.CanPickUp && CanReachPhone)
                        BeginPhoneAnswer();
                    return true;
                case FarmAction.Hideaway:
                    if(!farm.CanPickUp)
                        return false;
                    if(farm.machine == MachineStage.Heard)
                    {
                        StowTool();
                        farm.machine=MachineStage.BoxOpened;
                        sound.Store(false);
                    }
                    else if(farm.machine == MachineStage.BoxOpened)
                    {
                        StowTool();
                        farm.machine=MachineStage.HasKey;
                        sound.ReadLetter();
                    }
                    return true;
                case FarmAction.Shed:
                    if(farm.machine == MachineStage.HasKey)
                    {
                        farm.machine=MachineStage.Owned;
                        sound.Unlock();
                    }
                    return true;
                case FarmAction.Tractor:
                    if(farm.machine == MachineStage.Owned && farm.CanPickUp)
                        MountTractor();
                    return true;
                case FarmAction.Catalog:
                case FarmAction.Notebook:
                    OpenFarmBook(action==FarmAction.Notebook);
                    return true;
                default:
                    return false;
            }
        }

        private void OpenFarmBook(bool masterNotebook)
        {
            strikeAt=-1f;
            working=false;
            handTool.ShowOverlay(false);
            if(masterNotebook)
            {
                notebook.View.Begin(view);
                world.FoldNotebookTitle(true);
            }
            else
            {
                catalog.View.Begin(view);
                world.FoldCatalogTitle(true);
            }
            sound.ReadLetter();
            CaptureCursor(false);
        }

        internal void CloseFarmBook()
        {
            if(notebook.View.Open)
            {
                notebook.View.Close();
                world.FoldNotebookTitle(false);
            }
            else
            {
                catalog.View.Close();
                world.FoldCatalogTitle(false);
            }
            sound.ReadLetter();
            CaptureCursor(true);
        }

        internal void MakeCatalogOrder(Purchase item)
        {
            if(!catalog.View.Ready)
                return;
            if(item == Purchase.Scythe)
            {
                if(!farm.OrderScythe())
                    return;
                CloseFarmBook();
            }
            else
            {
                if(!Buy(item))
                    return;
                world.ShowFarmStock(farm,Time.unscaledTime,true);
            }
            sound.ReadLetter();
            Save();
        }

        internal void LearnFarmSkill(FarmSkill skill)
        {
            if(!notebook.View.Ready || !farm.progress.Learn(skill,farm.machine))
                return;
            if (FarmProgress.IsTractorSkill(skill))
                world.Tractor.SyncEquipment(world,farm);
            else if (skill == FarmSkill.Tie)
                world.SyncBundlingStation(farm);
            sound.Unlock();
            Save();
        }

        private void MountTractor()
        {
            StowTool();
            driving=true;
            working=false;
            strikeAt=-1f;
            handTool.ShowOverlay(false);
            player.enabled=false;
            yaw=world.Tractor.Body.eulerAngles.y;
            pitch=11f;
            prompt="Пробел  Косилка     E  Сойти";
            if(tractorEngine.clip!=null)
                tractorEngine.Play();
        }

        private void DriveTractor(float delta)
        {
            FarmTractor tractor=world.Tractor;
            yaw += Input.GetAxisRaw("Mouse X")*2.15f;
            pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*1.95f,-49f,64f);
            if(Input.GetKeyDown(KeyCode.E))
            {
                LeaveTractor();
                return;
            }
            if(Input.GetKeyDown(KeyCode.Space))
                tractor.ToggleBar();
            float steer=Held(KeyCode.D,KeyCode.RightArrow)-Held(KeyCode.A,KeyCode.LeftArrow);
            float throttle=Held(KeyCode.W,KeyCode.UpArrow)-Held(KeyCode.S,KeyCode.DownArrow);
            float from=tractor.Body.eulerAngles.y;
            int cut=tractor.Drive(world,farm,throttle,steer,delta);
            bool canUnload=tractor.CanUnloadTrailer && farm.progress.trailerWheat>0;
            if(canUnload && Input.GetKeyDown(KeyCode.R))
                UnloadTractor();
            yaw+=Mathf.DeltaAngle(from,tractor.Body.eulerAngles.y);
            player.transform.position=tractor.Body.position;
            view.transform.SetPositionAndRotation(tractor.Driver.position,Quaternion.Euler(pitch,yaw,0));
            tractorEngine.pitch=Mathf.MoveTowards(tractorEngine.pitch,throttle==0f?.77f:tractor.Cutting?1.08f:.94f,delta*1.8f);
            if(cut>0 && Time.unscaledTime >= cutAgain)
            {
                sound.Cut(true,cut);
                cutAgain=Time.unscaledTime+.31f;
            }
            prompt=tractor.Cutting?"Пробел  Поднять косилку     E  Сойти":"Пробел  Опустить косилку     E  Сойти";
            if(tractor.CanUnloadTrailer && farm.progress.trailerWheat>0)
                prompt+="     R  Разгрузить";
        }

        private void UnloadTractor()
        {
            farm.UnloadTrailer();
            world.Tractor.SyncEquipment(world,farm);
            world.ShowFarmStock(farm,Time.unscaledTime,true);
            sound.Store(true);
            Save();
        }

        private void LeaveTractor()
        {
            FarmTractor tractor=world.Tractor;
            Vector3 right=tractor.Body.right;
            Vector3 at=tractor.ExitPoint;
            Vector3 side=FarmLandscape.OnGround(at,.055f);
            if(Physics.CheckCapsule(side+Vector3.up*.39f,side+Vector3.up*1.35f,.26f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                side=FarmLandscape.OnGround(tractor.Body.position+right*1.45f,.055f);
            if(Physics.CheckCapsule(side+Vector3.up*.39f,side+Vector3.up*1.35f,.26f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                return;
            tractor.Stop();
            tractorEngine.Stop();
            driving=false;
            player.transform.position=side;
            player.enabled=true;
            vertical=0f;
            view.transform.localPosition=Vector3.up*1.59f;
            handTool.ShowOverlay(true);
            Aim();
            Save();
        }

        private void DrawDialogue(string caption)
        {
            if(caption==null)
                return;
            if(dialogueText==null)
            {
                Font font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                dialogueText=new GUIStyle { font=font, alignment=TextAnchor.MiddleCenter, wordWrap=true };
                dialogueSpeaker=new GUIStyle(dialogueText) { fontStyle=FontStyle.Bold };
                dialogueText.richText=true;
                dialogueText.normal.textColor=FarmWorld.Hex(0xfaf0d5);
                dialogueSpeaker.normal.textColor=FarmWorld.Hex(0xe4c282);
            }
            float scale=Mathf.Max(.65f,Mathf.Min(Screen.width/1600f,Screen.height/900f));
            float width=Mathf.Min(Screen.width*.88f,900f*scale);
            Rect rect = new Rect((Screen.width-width)*.5f,Screen.height-164f*scale,width,89f*scale);
            Color old=GUI.color;
            GUI.color=new Color(.095f,.12f,.10f,.91f);
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=old;
            dialogueSpeaker.fontSize=Mathf.RoundToInt(17f*scale);
            dialogueText.fontSize=Mathf.RoundToInt(24f*scale);
            GUI.Label(new Rect(rect.x+15*scale,rect.y+4*scale,width-30*scale,24*scale),"Дядюшка Дэвид",dialogueSpeaker);
            GUI.Label(new Rect(rect.x+18*scale,rect.y+27*scale,width-36*scale,55*scale),caption,dialogueText);
        }
    }
}
