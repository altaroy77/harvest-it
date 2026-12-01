using UnityEngine;

namespace WheatHarvest
{
    internal sealed class BarnGateLeaf
    {
        private const float Speed = 1.46f, Acceleration = 3.5f, Reach = 1.65f;
        private const float Travel = FarmPlan.BarnGateHalf-FarmPlan.BarnGateOpenOverlap-.008f;
        internal const float RollerRadius = .073f;
        private readonly Transform model;
        private readonly BoxCollider panel;
        private readonly Vector3 openPosition;
        private readonly int side;
        private readonly Transform[] rollers = new Transform[2];
        private readonly Collider[] obstacles = new Collider[24];
        private int rollerCount;
        private float slide, velocity, goal;

        internal float Closure => slide/Travel;
        internal bool Moving => slide != goal;
        internal string Hint => (Moving ? goal == 0f : slide < Travel*.5f) ? "E  Закрыть створку" : "E  Открыть створку";

        internal BarnGateLeaf(Transform model,BoxCollider panel,int side,float savedClosure)
        {
            this.model = model;
            this.panel = panel;
            this.side = side;
            openPosition = model.localPosition;
            goal = NormalizeClosure(savedClosure)*Travel;
            Pose(goal);
        }

        internal static float NormalizeClosure(float value) => float.IsFinite(value) ? Mathf.Clamp01(value) : 0f;
        internal static bool WithinReach(Vector3 eye,Vector3 handle) => (eye-handle).sqrMagnitude <= Reach*Reach;

        internal void AddRoller(Transform wheel)
        {
            rollers[rollerCount++] = wheel;
            wheel.localRotation = RollerRotation();
        }

        internal void Toggle()
        {
            goal = (Moving ? goal == 0f : slide < Travel*.5f) ? Travel : 0f;
            if (!Moving)
                velocity = 0f;
        }

        internal void Step(float delta)
        {
            if (!Moving || delta <= 0f)
                return;
            float distance = goal-slide;
            float approach = Mathf.Min(Speed,Mathf.Sqrt(2f*Acceleration*Mathf.Abs(distance)));
            velocity = Mathf.MoveTowards(velocity,Mathf.Sign(distance)*approach,Acceleration*delta);
            float next = Mathf.Clamp(slide+velocity*delta,0f,Travel);
            if (Mathf.Sign(velocity) == Mathf.Sign(distance) && Mathf.Abs(next-slide) >= Mathf.Abs(distance))
                next = goal;
            if (Blocked(-side*(next-slide)))
                velocity = 0f;
            else
            {
                Pose(next);
                if (!Moving)
                    velocity = 0f;
            }
        }

        private bool Blocked(float step)
        {
            if (step == 0f)
                return false;
            // Look ahead only at the strip of floor that the leading edge is about to cross.
            Vector3 center = panel.center+Vector3.right*(Mathf.Sign(step)*panel.size.x*.5f+step*.5f);
            Vector3 half = new Vector3(Mathf.Abs(step)*.5f+.025f,panel.size.y*.5f,panel.size.z*.5f+.026f);
            int count = Physics.OverlapBoxNonAlloc(model.TransformPoint(center),half,obstacles,model.rotation,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for (int i=0;i<count;i++)
            {
                Collider hit = obstacles[i];
                if (hit is CharacterController || hit.attachedRigidbody != null ||
                    (hit.TryGetComponent(out FarmUse use) && use.Action == FarmAction.Wheelbarrow))
                    return true;
            }
            return count == obstacles.Length;
        }

        private Quaternion RollerRotation() => Quaternion.AngleAxis(side*slide/RollerRadius*Mathf.Rad2Deg,Vector3.forward);

        private void Pose(float distance)
        {
            slide = distance;
            model.localPosition = openPosition-Vector3.right*(side*slide);
            Quaternion turn = RollerRotation();
            for (int i=0;i<rollerCount;i++)
                rollers[i].localRotation = turn;
        }
    }
}
