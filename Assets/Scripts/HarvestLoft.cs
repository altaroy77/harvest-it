using UnityEngine;

namespace WheatHarvest
{
    public sealed partial class HarvestGame
    {
        private bool climbing, mountingLadder;
        private float ladderDistance;

        private void GrabLoftLadder()
        {
            FarmLadder ladder = world.LoftLadder;
            if (!farm.CanPickUp || dragged != null || !ladder.CanReach(player.transform.position))
                return;

            StowTool();
            ladderDistance = player.transform.position.y >= ladder.MidHeight ? ladder.Length : 0f;
            climbing = mountingLadder = true;
            vertical = 0f;
            prompt = "W / S  Подняться / спуститься";
        }

        private void UpdateLadder(float now,float delta)
        {
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space))
            {
                LeaveLadder();
                return;
            }
            int direction = Held(KeyCode.W,KeyCode.UpArrow)-Held(KeyCode.S,KeyCode.DownArrow);
            if (MoveOnLadder(direction,delta) && now >= footstepsAgain)
            {
                sound.Step(player.transform.position,false);
                footstepsAgain = now + .28f;
            }
            prompt = climbing ? "W / S  Подняться / спуститься    E  Отпустить" : null;
            if (now >= saveAgain)
                Save();
        }

        private bool MoveOnLadder(int direction,float delta)
        {
            FarmLadder ladder = world.LoftLadder;
            Vector3 before = player.transform.position;
            if (mountingLadder)
            {
                var mount = ladder.At(ladderDistance);
                player.Move(Vector3.MoveTowards(before,mount,3.8f*delta)-before);
                mountingLadder = (mount-player.transform.position).sqrMagnitude > .025f*.025f;
                return false;
            }
            if (direction == 0)
                return false;
            float next = Mathf.Clamp(ladderDistance + direction * 1.48f * delta,0f,ladder.Length);
            Vector3 target = ladder.At(next);
            player.Move(target-before);
            if ((target-player.transform.position).sqrMagnitude > .065f*.065f)
                return false;
            ladderDistance = next;
            if ((direction > 0 && next >= ladder.Length) || (direction < 0 && next <= 0f))
                LeaveLadder();
            return (player.transform.position-before).sqrMagnitude > .004f*.004f;
        }

        private void LeaveLadder()
        {
            climbing = mountingLadder = false;
            vertical = 0f;
            prompt = null;
        }
    }
}
