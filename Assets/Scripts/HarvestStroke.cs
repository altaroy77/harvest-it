using UnityEngine;

namespace WheatHarvest
{
    internal readonly struct HarvestStroke
    {
        internal readonly Vector3 Origin;
        private readonly Vector3 forward, right;
        private readonly bool scythe, machine;

        internal HarvestStroke(Vector3 feet, Vector3 heading, bool withScythe, bool cuttingBar = false)
        {
            Origin = feet;
            forward = heading;
            right = Vector3.Cross(Vector3.up, heading);
            scythe = withScythe;
            machine = cuttingBar;
        }

        internal bool Covers(Vector2 point)
        {
            Vector3 offset = new Vector3(point.x - Origin.x, 0f, point.y - Origin.z);
            float across = Vector3.Dot(offset, right);
            float ahead = Vector3.Dot(offset, forward);
            if (machine)
                return Mathf.Abs(across) < 1.19f && ahead > -.34f && ahead < .68f;
            if (ahead <= 0f)
                return false;
            float angle = Mathf.Atan2(across, ahead) * Mathf.Rad2Deg;
            float from = scythe ? 73f : 48f, to = scythe ? -67f : -41f;
            if (angle > from || angle < to)
                return false;
            float t = (from - angle) / (from - to);
            float radius = scythe ? 1.69f - .16f * t : 1.36f - .39f * t;
            float edge = Mathf.Sin(t * Mathf.PI);
            float halfWidth = Mathf.Lerp(.075f, scythe ? .48f : .32f, edge);
            return Mathf.Abs(Mathf.Sqrt(across * across + ahead * ahead) - radius) < halfWidth;
        }
    }
}
