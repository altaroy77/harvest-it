using System;
using System.Collections.Generic;
using UnityEngine;

namespace WheatHarvest
{
    internal static class FarmPlan
    {
        internal static readonly Vector3 Barn = new Vector3(-58f, 0f, -32f);
        internal static readonly Vector3 WorkshopOffset = new Vector3(5.47f, 0f, -.72f);
        internal const float WorkshopHalfWidth = 2.24f, WorkshopHalfDepth = 2.30f;
        internal const float WorkshopJoin = .45f, WorkshopPassage = .84f;
        internal static readonly Vector3 TrailerPad = Barn + new Vector3(4.9f,0f,3.8f);
        internal static readonly Vector3 WheelbarrowBay = Barn + new Vector3(-3.64f,0f,4.62f);
        internal static readonly Vector3 WheelbarrowIntake = Barn + new Vector3(-2.31f,0f,3.03f);
        internal static readonly Vector3 Mill = new Vector3(-292f, 0f, 176f);
        internal static readonly Vector3 Bakery = new Vector3(-141f, 0f, -60f);

        internal static bool InWorkshop(Vector3 point)
        {
            Vector3 local = point - Barn - WorkshopOffset;
            return Mathf.Abs(local.x) <= WorkshopHalfWidth && Mathf.Abs(local.z) <= WorkshopHalfDepth;
        }

        internal static readonly Parcel[] Plots =
        {
            new Parcel(18f, Outline(
                -68,-2, -31,3, 10,3.8f, 14.8f,36, 16,83, 30,143, 49,212, 48,273,
                31,337, -1,404, -28,484, -66,531, -124,552, -213,544, -253,498,
                -271,418, -262,372, -285,308, -279,236, -231,180, -171,109, -126,64, -91,24)),
            new Parcel(-37f, Outline(
                18,9.3f, 61,7.7f, 115,16, 179,31, 250,48, 327,88, 371,155, 387,239,
                382,326, 350,418, 336,480, 281,495, 233,574, 173,646, 115,614, 83,548,
                54,474, 51,410, 69,342, 91,281, 103,218, 87,163, 48,121,
                24,93, 17.2f,68, 17.9f,36))
        };

        internal static readonly Parcel[] OuterParcels =
        {
            new Parcel(28, Outline(-1180,-265, -954,-403, -681,-335, -499,-131, -434,33,
                -492,237, -706,221, -1008,108, -1203,47)),
            new Parcel(-14, Outline(-931,263, -733,267, -514,309, -375,373, -365,504,
                -485,668, -722,659, -931,570, -973,449)),
            new Parcel(-39, Outline(-542,788, -335,650, -170,617, 5,710, 65,842,
                -36,1014, -292,1130, -485,1048, -580,931)),
            new Parcel(19, Outline(113,720, 229,682, 390,615, 619,623, 743,741, 719,942,
                534,1128, 297,1106, 160,971, 89,869)),
            new Parcel(9, Outline(462,117, 683,93, 844,162, 901,310, 844,483,
                688,567, 511,543, 436,436, 419,293)),
            new Parcel(43, Outline(245,-289, 466,-384, 701,-357, 875,-270, 906,-93,
                728,25, 490,28, 293,-61)),
            new Parcel(-6, Outline(-348,-544, -111,-604, 145,-528, 254,-418, 194,-260,
                38,-173, -148,-200, -358,-330)),
            new Parcel(24, Outline(-1110,849, -913,735, -716,741, -661,910, -750,1132,
                -981,1271, -1154,1189, -1215,1021)),
            new Parcel(-32, Outline(794,719, 1018,587, 1253,597, 1337,807, 1294,1021,
                1071,1161, 847,1053, 763,894))
        };

        internal static readonly Lane[] Lanes =
        {
            new Lane(2.55f, Outline(-515,-244, -371,-166, -273,-114, -196,-85, -147,-65,
                -109,-53, -78,-37, -54,-26, -21,-21, 17,-22, 61,-30, 111,-31, 161,-21,
                206,-10, 269,13, 332,43, 416,72, 507,58)),
            new Lane(1.69f, Outline(-78,-37, -107,-22, -124,-5, -151,23, -175,48, -213,83,
                -248,115, -271,147, -288,169, -307,186, -326,230, -345,299,
                -340,381, -323,447, -278,513, -229,560, -150,584)),
            new Lane(1.64f, Outline(12,-22, 15,-7, 16.4f,5, 16.1f,38, 17.1f,75, 32,107, 62,148,
                85,186, 88,226, 84,268, 66,317, 51,355, 38,399, 36,443,
                47,500, 76,566, 100,624, 117,663, 151,702)),
            new Lane(1.57f, Outline(61,-30, 70,-15, 70,1.8f, 55,8.2f)),
            new Lane(1.08f, Outline(-54,-26, -51,-15, -45,-5, -40,3)),
            new Lane(1.26f, Outline(-147,-65, -145,-68, -153,-80, -161,-92, -185,-98)),
            new Lane(1.53f, Outline(416,72, 431,125, 424,181, 426,248, 418,334, 396,410,
                362,488, 305,565, 246,626, 199,683, 151,702))
        };

        private static readonly Vector2[] Hollow = Outline(15,-45, 16,45, 23,99, 55,152, 74,211, 72,269,
            59,310, 38,365, 27,419, 28,454, 48,521, 73,580, 112,649, 166,723, 260,873);

        internal static float HollowX(float z)
        {
            if (z <= Hollow[0].y)
                return Hollow[0].x;
            for (int i = 1; i < Hollow.Length; i++)
                if (z <= Hollow[i].y)
                {
                    float t = Mathf.InverseLerp(Hollow[i - 1].y, Hollow[i].y, z);
                    return Mathf.SmoothStep(Hollow[i - 1].x, Hollow[i].x, t);
                }
            return Hollow[Hollow.Length - 1].x;
        }

        internal static bool Playable(Vector3 point)
        {
            return point.x >= -477f && point.x <= 469f && point.z >= -223f && point.z <= 742f;
        }

        internal static Vector2[] Outline(params float[] coordinates)
        {
            Vector2[] points = new Vector2[coordinates.Length / 2];
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector2(coordinates[i * 2], coordinates[i * 2 + 1]);
            return points;
        }

        internal static Vector2 Catmull(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2
                + (-a + 3f * b - 3f * c + d) * t3) * .5f;
        }

        internal static float SegmentDistanceSquared(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 along = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(point - a, along) / Mathf.Max(.000001f, along.sqrMagnitude));
            return (point - a - t * along).sqrMagnitude;
        }

        internal sealed class Parcel
        {
            internal readonly Vector2[] Edge;
            internal readonly Vector2 Min, Max;
            internal readonly float RowAngle;

            internal Parcel(float angle, Vector2[] corners)
            {
                RowAngle = angle;
                var samples = new List<Vector2>();
                int count = corners.Length;
                for (int i = 0; i < count; i++)
                {
                    Vector2 b = corners[i], c = corners[(i + 1) % count];
                    float countSteps = Mathf.Max(1f, Mathf.Ceil(Vector2.Distance(b, c) / 9f));
                    for (int j = 0; j < countSteps; j++)
                    {
                        float t = j / countSteps;
                        Vector2 curved = Catmull(corners[(i + count - 1) % count], b, c, corners[(i + 2) % count], t);
                        samples.Add(Vector2.Lerp(Vector2.Lerp(b, c, t), curved, .72f));
                    }
                }
                Edge = samples.ToArray();
                Min = Max = Edge[0];
                foreach (Vector2 point in Edge)
                {
                    Min = Vector2.Min(Min, point);
                    Max = Vector2.Max(Max, point);
                }
            }

            internal bool InBounds(Vector2 point, float pad) =>
                point.x >= Min.x - pad && point.x <= Max.x + pad && point.y >= Min.y - pad && point.y <= Max.y + pad;

            internal float Distance(Vector2 point, float limit)
            {
                if (!InBounds(point, limit))
                    return -limit;
                float nearest = limit * limit;
                bool inside = false;
                for (int i = 0, j = Edge.Length - 1; i < Edge.Length; j = i++)
                {
                    Vector2 a = Edge[j], b = Edge[i];
                    if ((a.y > point.y) != (b.y > point.y)
                        && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                        inside = !inside;
                    nearest = Mathf.Min(nearest, SegmentDistanceSquared(point, a, b));
                }
                return Mathf.Sqrt(nearest) * (inside ? 1f : -1f);
            }

            internal bool Scanline(float z, out float left, out float right)
            {
                left = float.PositiveInfinity;
                right = float.NegativeInfinity;
                for (int i = 0, j = Edge.Length - 1; i < Edge.Length; j = i++)
                {
                    Vector2 a = Edge[j], b = Edge[i];
                    if ((a.y > z) == (b.y > z))
                        continue;
                    float x = Mathf.LerpUnclamped(a.x, b.x, (z - a.y) / (b.y - a.y));
                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x);
                }
                return left < right;
            }
        }

        internal sealed class Lane
        {
            internal readonly float Width;
            internal readonly Vector2[] Knots;

            internal Lane(float width, Vector2[] points)
            {
                Width = width;
                Knots = points;
            }
        }
    }
}
