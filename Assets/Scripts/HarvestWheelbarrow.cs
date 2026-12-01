using UnityEngine;

namespace WheatHarvest
{
    public sealed partial class HarvestGame
    {
        private string WheelbarrowHint()
        {
            if (farm.HasHandWheat)
                return farm.wheelbarrowWheat<FarmWheelbarrow.Capacity ? "E  Положить пшеницу в тачку" : "Тачка полна";
            if (!farm.CanPickUp)
                return ClearHandsHint;
            return FarmWheelbarrow.NearHandles(player.transform.position,world.Wheelbarrow.HandleStand)
                ? "F  Взяться за ручки" : "Подойди к ручкам тачки";
        }

        private bool TryStartWheelbarrow()
        {
            FarmWheelbarrow cart=world.Wheelbarrow;
            Vector3 feet=player.transform.position, stand=cart.HandleStand;
            float heading=cart.Body.eulerAngles.y;
            if (!farm.CanPickUp || !FarmWheelbarrow.NearHandles(feet,stand) || !cart.CanPushFrom(stand,heading,player))
                return false;
            Vector3 correction=stand-feet;
            correction.y=0f;
            player.Move(correction);
            Vector3 remaining=stand-player.transform.position;
            remaining.y=0f;
            if (remaining.sqrMagnitude>.16f*.16f || !cart.CanPushFrom(player.transform.position,heading,player))
                return false;
            StowTool();
            yaw=heading;
            Aim();
            cart.BeginPush(player.transform.position,yaw);
            Save();
            return true;
        }

        private void UpdateWheelbarrow(float now,float delta)
        {
            FarmWheelbarrow cart=world.Wheelbarrow;
            int tool=Input.GetKeyDown(KeyCode.Alpha1)?0:
                Input.GetKeyDown(KeyCode.Alpha2) && farm.Owns(Purchase.Scythe)?1:FarmState.Stowed;
            if (!cart.Tipping && (Input.GetKeyDown(KeyCode.F) || tool!=FarmState.Stowed))
            {
                cart.Park();
                if (tool!=FarmState.Stowed)
                    SetTool(tool);
                else
                    Save();
                prompt=null;
                return;
            }

            pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2.12f,-74f,77f);
            bool walking=false;
            if (cart.Tipping)
                Aim();
            else
            {
                int ahead=Held(KeyCode.W,KeyCode.UpArrow)-Held(KeyCode.S,KeyCode.DownArrow);
                int steer=Held(KeyCode.D,KeyCode.RightArrow)-Held(KeyCode.A,KeyCode.LeftArrow);
                float turn=Input.GetAxisRaw("Mouse X")*2.3f+steer*82f*delta;
                walking=MoveWheelbarrow(ahead,turn,delta);
                if (Input.GetKeyDown(KeyCode.E))
                    TipWheelbarrow();
            }
            if (walking && now>=footstepsAgain)
            {
                sound.Step(player.transform.position,false);
                footstepsAgain=now+.49f;
            }
            prompt=cart.Tipping || !cart.Pushing?null:cart.AtIntake && farm.wheelbarrowWheat>0
                ? "E  Высыпать пшеницу    F  Поставить тачку" : "F  Поставить тачку";
            if (now>=saveAgain)
                Save();
        }

        private bool MoveWheelbarrow(int ahead,float turn,float delta)
        {
            FarmWheelbarrow cart=world.Wheelbarrow;
            Vector3 before=player.transform.position;
            float previousYaw=yaw;
            float heading=cart.Turn(before,yaw,Mathf.Clamp(turn,-110f*delta,110f*delta),player);
            yaw=Mathf.Repeat(heading+180f,360f)-180f;
            Aim();
            Vector3 direction=player.transform.forward;
            Vector3 motion=direction*(ahead>=0 ? ahead*3.1f : ahead*1.65f);
            if (!cart.CanMove(before,motion*delta,yaw,player))
                motion=Vector3.zero;
            bool walking=MoveBody(motion,false,delta);
            Vector3 feet=player.transform.position;
            if (!cart.CanPushFrom(feet,yaw,player))
            {
                Vector3 retreat=before-feet;
                retreat.y=0f;
                player.Move(retreat);
                yaw=previousYaw;
                Aim();
                feet=player.transform.position;
                if (!cart.CanPushFrom(feet,yaw,player))
                {
                    cart.Park();
                    Save();
                    return false;
                }
                walking=false;
            }
            cart.Follow(feet,yaw,Vector3.Dot(feet-before,direction));
            return walking;
        }

        private bool TipWheelbarrow()
        {
            FarmWheelbarrow cart=world.Wheelbarrow;
            if (!cart.Pushing || cart.Tipping || !cart.AtIntake || farm.UnloadWheelbarrow()==0)
                return false;
            cart.Tip();
            sound.Store(true);
            world.ShowFarmStock(farm,Time.unscaledTime,true);
            Save();
            return true;
        }
    }
}
