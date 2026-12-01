using UnityEngine;

namespace WheatHarvest
{
    public sealed partial class HarvestGame
    {
        private enum LetterPhase { Resting, Taking, Reading, Replacing }

        private LetterPhase letterPhase;
        private float letterLift;
        private Vector2 letterTilt;

        private bool LetterInHands => letterPhase!=LetterPhase.Resting;
        private bool LetterReadyToRead => letterPhase==LetterPhase.Reading;

        private void BeginLetterReading()
        {
            if (LetterInHands || !farm.CanPickUp || dragged!=null || !world.CanReachLetter(view.transform.position))
                return;
            StowTool();
            handTool.CancelSwing();
            handTool.MatchWorldProjection(view,true);
            letterLift = 0f;
            letterTilt = Vector2.zero;
            letterPhase = LetterPhase.Taking;
            world.HoldLetter(true);
            sound.ReadLetter();
            prompt = null;
        }

        private void ReturnHeldLetter()
        {
            if (!LetterInHands || letterPhase==LetterPhase.Replacing)
                return;
            letterPhase = LetterPhase.Replacing;
            sound.ReadLetter();
        }

        private void TickHeldLetter(float delta)
        {
            if (Input.GetKeyDown(KeyCode.E))
                ReturnHeldLetter();
            MoveBody(Vector3.zero,false,delta);
            bool returning = letterPhase==LetterPhase.Replacing;
            letterLift = Mathf.MoveTowards(letterLift,returning ? 0f : 1f,delta/(returning ? .47f : .57f));
            Vector2 tilt = LetterReadyToRead ? new Vector2(Input.GetAxisRaw("Mouse X"),-Input.GetAxisRaw("Mouse Y"))*4.3f : Vector2.zero;
            letterTilt = Vector2.Lerp(letterTilt,Vector2.ClampMagnitude(tilt,9f),1f-Mathf.Exp(-11f*delta));
            world.PoseHeldLetter(handTool.OverlayCamera,letterLift,letterTilt);
            if (returning && letterLift==0f)
            {
                world.HoldLetter(false);
                handTool.MatchWorldProjection(view,false);
                letterPhase = LetterPhase.Resting;
            }
            else if (letterPhase==LetterPhase.Taking && letterLift==1f)
            {
                letterPhase = LetterPhase.Reading;
                farm.letterRead = true;
                Save();
            }
        }
    }
}
