using UnityEngine;

namespace WheatHarvest
{
    public sealed partial class HarvestGame
    {
        private enum PhoneAnswer { Idle, Approach, Lift, Listen, Replace }

        private PhoneAnswer phoneAnswer;
        private Vector3 phoneDestination;
        private float phoneProgress, phoneWalkSpeed, phoneBlocked;
        private bool walkingToDoor;

        private bool AnsweringPhone => phoneAnswer != PhoneAnswer.Idle;
        private bool CanReachPhone
        {
            get
            {
                if (AnsweringPhone || dragged != null)
                    return false;
                Vector3 local = world.PhoneMount.parent.InverseTransformPoint(player.transform.position);
                return local.z > .05f && (local.z > .91f || Mathf.Abs(local.x) < .35f);
            }
        }

        private void BeginPhoneAnswer()
        {
            StowTool();
            Transform booth = world.PhoneMount.parent;
            Vector3 local = booth.InverseTransformPoint(player.transform.position);
            walkingToDoor = local.z > .91f && Mathf.Abs(local.x - .06f) > .20f;
            phoneDestination = booth.TransformPoint(new Vector3(.06f,0f,walkingToDoor ? 1.06f : .27f));
            phoneAnswer = PhoneAnswer.Approach;
            phoneProgress = phoneWalkSpeed = phoneBlocked = 0f;
            strikeAt = -1f;
            working = false;
            prompt = null;
            handTool.ShowOverlay(false);
        }

        private void TickPhoneAnswer(float now, float delta, bool completed, bool interact)
        {
            if (interact)
            {
                if (phoneAnswer == PhoneAnswer.Approach)
                {
                    EndPhoneAnswer();
                    return;
                }
                if ((phoneAnswer == PhoneAnswer.Lift || phoneAnswer == PhoneAnswer.Listen) && phone.TryHangUp())
                {
                    ReturnPhone();
                    Save();
                }
            }
            if (completed)
                ReturnPhone();

            if (phoneAnswer == PhoneAnswer.Approach)
            {
                ApproachPhone(now,delta);
                return;
            }
            MoveBody(Vector3.zero,false,delta);
            if (phoneAnswer != PhoneAnswer.Listen)
            {
                bool lifting = phoneAnswer == PhoneAnswer.Lift;
                phoneProgress = Mathf.MoveTowards(phoneProgress,lifting ? 1f : 0f,delta / (lifting ? .69f : .54f));
                Vector3 focus = Vector3.Lerp(world.Handset.Seat,world.PhoneMount.position + Vector3.up * .106f,
                    Mathf.SmoothStep(0f,1f,phoneProgress));
                FaceTelephone(focus,delta);
                world.Handset.Pose(view,phoneProgress);
                if (lifting && phoneProgress == 1f)
                {
                    phoneAnswer = PhoneAnswer.Listen;
                    phone.StartCall();
                }
                else if (!lifting && phoneProgress == 0f)
                {
                    world.Handset.Replace();
                    phone.ReplaceReceiver();
                    EndPhoneAnswer();
                }
            }
            prompt = phoneAnswer == PhoneAnswer.Listen && !phone.MustListen ? "E  Повесить трубку" : null;
        }

        private void ApproachPhone(float now, float delta)
        {
            Vector3 start = player.transform.position;
            sound.UpdateAmbience(start,world.HasStandingWheat(start),now,delta);
            FaceTelephone(world.Handset.Seat,delta);
            Vector3 offset = phoneDestination - start;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance < .026f)
            {
                if (walkingToDoor)
                {
                    walkingToDoor = false;
                    phoneDestination = world.PhoneMount.parent.TransformPoint(new Vector3(.06f,0f,.27f));
                }
                else
                {
                    phoneAnswer = PhoneAnswer.Lift;
                    phone.LiftReceiver();
                }
                return;
            }
            if (delta <= 0f)
                return;

            float speed = walkingToDoor ? 2.45f : Mathf.Clamp(distance * 5.5f,.64f,2.45f);
            phoneWalkSpeed = Mathf.MoveTowards(phoneWalkSpeed,speed,delta * 9f);
            bool walking = MoveBody(offset.normalized * Mathf.Min(phoneWalkSpeed,distance / delta),false,delta);
            if (walking && now >= footstepsAgain)
            {
                sound.Step(player.transform.position,false);
                footstepsAgain = now + .44f;
            }
            float progress = Vector3.Dot(player.transform.position - start,offset.normalized);
            phoneBlocked = progress < delta * .13f ? phoneBlocked + delta : 0f;
            if (phoneBlocked > .38f)
                EndPhoneAnswer();
        }

        private void FaceTelephone(Vector3 point, float delta)
        {
            Vector3 direction = point - view.transform.position;
            float turn = Mathf.Atan2(direction.x,direction.z) * Mathf.Rad2Deg;
            float tilt = -Mathf.Atan2(direction.y,new Vector2(direction.x,direction.z).magnitude) * Mathf.Rad2Deg;
            float follow = 1f - Mathf.Exp(-8f * delta);
            yaw = Mathf.LerpAngle(yaw,turn,follow);
            pitch = Mathf.Lerp(pitch,tilt,follow);
            Aim();
        }

        private void ReturnPhone()
        {
            phoneAnswer = PhoneAnswer.Replace;
            prompt = null;
        }

        private void EndPhoneAnswer()
        {
            phoneAnswer = PhoneAnswer.Idle;
            handTool.ShowOverlay(true);
            prompt = null;
        }
    }
}
