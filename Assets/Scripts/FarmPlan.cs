using System;
using System.Collections.Generic;
using UnityEngine;

namespace WheatHarvest
{
    internal static class FarmPlan
    {
        internal static readonly Vector3 Barn = new Vector3(-58f, 0f, -32f);
        internal const float BarnLeft = -10.75f, BarnRight = 3.25f, BarnBack = -9.05f, BarnFront = 2.45f;
        internal const float BarnMid = (BarnLeft + BarnRight) * .5f, BarnGateHalf = 2.36f;
        internal const float BarnRampEnd = 5.35f, BarnSillEnd = 3.08f, BarnRampShoulder = .67f;
        internal const float BarnBaseOffset = .14f, BarnFloor = .085f;
        internal const float BarnGateOpenOverlap = .22f;
        internal const float BarnLetterX = BarnMid + BarnGateHalf * 1.5f - BarnGateOpenOverlap;
        internal const float LoadingFoot = BarnFront+.30f, LoadingCrest = 3.83f, LoadingEnd = 5.75f;
        internal const float LoadingLeft = -2.70f, LoadingRight = -1.15f;
        internal const float LoadingEntryLeft = -2.66f, LoadingEntryRight = -1.65f;
        internal static readonly Vector2 BarnYard = new Vector2(Barn.x - 3.9f, Barn.z + .1f);
        internal static readonly Vector2 MarketBay = new Vector2(-56.60f,-27.78f);
        internal const float MarketRoadX = -43.8f;
        internal const float MarketBackAxle = 1.43f, MarketWheelOffset = .893f;
        internal static readonly Vector3 TractorShed = new Vector3(-77f, 0f, -36f);
        internal static readonly Vector3 WorkshopOffset = new Vector3(5.47f, 0f, -.72f);
        internal const float WorkshopHalfWidth = 2.24f, WorkshopHalfDepth = 2.30f;
        internal const float WorkshopJoin = .45f, WorkshopPassage = .84f;
        internal static readonly Vector3 TrailerPad = Barn + new Vector3(4.9f,0f,3.8f);
        internal static readonly Vector3 WheelbarrowBay = Barn + new Vector3(-8.14f,0f,4.50f);
        internal static readonly Vector3 WheelbarrowIntake = Barn + new Vector3(-9.12f,0f,3.03f);
        internal static readonly Vector3 Mill = new Vector3(-292f, 0f, 176f);
        internal static readonly Vector3 Bakery = new Vector3(-141f, 0f, -60f);

        internal static bool InBarn(Vector3 point, float margin = 0f)
        {
            Vector3 local = point - Barn;
            return local.x >= BarnLeft - margin && local.x <= BarnRight + margin
                && local.z >= BarnBack - margin && local.z <= BarnFront + margin;
        }

        internal static bool OnBarnRamp(Vector3 point)
        {
            Vector3 local = point - Barn;
            return local.z > BarnFront && local.z < BarnRampEnd &&
                Mathf.Abs(local.x - BarnMid) < BarnRampHalfWidth(local.z) + BarnRampShoulder;
        }

        internal static float BarnRampHalfWidth(float localZ) =>
            BarnGateHalf + .27f * Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(BarnFront,BarnRampEnd,localZ));

        internal static void LoadingEdges(float z,out float left,out float right)
        {
            float t = Mathf.InverseLerp(LoadingFoot,LoadingCrest,z);
            left = Mathf.Lerp(LoadingEntryLeft,LoadingLeft,t);
            right = Mathf.Lerp(LoadingEntryRight,LoadingRight,t);
        }

        internal static bool OnLoadingDeck(Vector3 point)
        {
            Vector3 local = point-Barn;
            LoadingEdges(local.z,out float left,out float right);
            return local.z >= LoadingFoot && local.z <= LoadingEnd && local.x >= left && local.x <= right;
        }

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

        internal static readonly Lane MainRoad = new Lane("Village road through the farmyard", 2.48f, Outline(
            -515,-244, -371,-166, -273,-114, -222,-96, -196,-85, -177,-78.8f, -160,-75.8f, -144,-72.2f,
            -133,-66.6f, -123,-57.7f, -108,-49.2f, -96,-42, -87,-34, -79,-27.9f,
            -72.4f,-24.95f, -64,-23.8f, -55.5f,-23.75f, -43,-23.8f, -26,-22.1f, -7,-21.65f,
            12,-22, 33,-25, 61,-30, 111,-31, 161,-21, 206,-10, 269,13, 332,43, 416,72, 507,58),
            wear: 1f, fadeIn: 8f, fadeOut: 8f);

        internal static readonly Lane MarketApron = BuildMarketApron();

        private static Lane BuildMarketApron()
        {
            float join = MainRoad.DistanceAtX(MarketRoadX);
            Vector2 finish = MainRoad.At(join);
            Vector2 road = (MainRoad.At(join+1.35f)-MainRoad.At(join-1.35f)).normalized;
            Vector2 first = MarketBay+Vector2.right*5.60f, last = finish-road*4.30f;
            var knots = new Vector2[41];
            for (int i=0;i<knots.Length;i++)
            {
                float t = i/(float)(knots.Length-1), u = 1f-t;
                knots[i] = u*u*u*MarketBay+3f*u*u*t*first+3f*u*t*t*last+t*t*t*finish;
            }
            return new Lane("Wheel tracks into the barn loading bay",2.01f,knots,wear:.63f,fadeIn:1.04f,fadeOut:2.08f);
        }

        internal static readonly Lane[] Lanes =
        {
            MainRoad,
            new Lane("Mill lane past the west fields", 1.69f, Outline(-87,-34, -94,-27, -107,-19, -124,-5,
                -151,23, -175,48, -213,83, -248,115, -271,147, -283,161, -283.9f,170.5f, -282.5f,179,
                -288,196, -311,224, -331,261, -345,299, -340,381, -323,447, -278,513, -229,560, -150,584)),
            new Lane("Lane between the two fields", 1.48f, Outline(12,-22, 14.2f,-11, 15.4f,5, 16.15f,36,
                16.35f,65, 17.22f,78, 20,91, 28,106, 52,142, 77,178,
                85,186, 88,226, 84,268, 66,317, 51,355, 38,399, 36,443,
                47,500, 76,566, 100,624, 117,663, 151,702)),
            new Lane("Near field entrance", 1.42f, Outline(-50,-23.77f, -47.8f,-20.4f, -45.6f,-14.5f,
                -44.4f,-7, -44.3f,.30f), fadeOut: 2.6f),
            new Lane("Tractor shed apron", 1.55f, Outline(-81f,-29.4f, -78.3f,-29.45f, -77.2f,-30.73f,
                TractorShed.x,TractorShed.z + 3.04f), wear: .46f, fadeIn: 1.15f, fadeOut: .82f),
            new Lane("Barn doors apron", 1.53f, Outline(-57.8f,-23.75f, -60.05f,-24.45f, -61.58f,-25.86f,
                Barn.x + BarnMid,Barn.z + BarnRampEnd), wear: .39f, fadeIn: 1.2f, fadeOut: .83f),
            new Lane("Bakery loading apron", 1.20f, Outline(-146.5f,-72.9f, -144.3f,-71.35f, -142.2f,-68.86f,
                Bakery.x - .78f,Bakery.z - 4.81f), wear: .38f, fadeIn: 1.7f, fadeOut: 1.5f),
            new Lane("Mill grain intake approach", 1.16f, Outline(-283.6f,167.2f, -285,169.8f,
                -287.6f,170.8f, Mill.x + 1.22f,Mill.z - 4.15f), wear: .38f, fadeIn: 1.5f, fadeOut: 1.55f),
            new Lane("Far ridge boundary road", 1.53f, Outline(416,72, 431,125, 424,181, 426,248, 418,334, 396,410,
                362,488, 305,565, 246,626, 199,683, 151,702)),
            MarketApron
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
            internal readonly string Name;
            internal readonly float Width, Wear, FadeIn, FadeOut;
            internal readonly Vector2[] Points;
            internal readonly float[] Metres;
            private readonly Rect bounds;

            internal Lane(string name, float width, Vector2[] knots, float wear = .59f,
                float fadeIn = 2.4f, float fadeOut = 6f)
            {
                Name = name;
                Width = width;
                Wear = wear;
                FadeIn = fadeIn;
                FadeOut = fadeOut;
                var samples = new List<Vector2>();
                for (int i = 0; i < knots.Length - 1; i++)
                {
                    Vector2 a = knots[Mathf.Max(0, i - 1)], b = knots[i];
                    Vector2 c = knots[i + 1], d = knots[Mathf.Min(knots.Length - 1, i + 2)];
                    int steps = Mathf.CeilToInt(Vector2.Distance(b, c) / 1.1f);
                    for (int step = 0; step < steps; step++)
                        samples.Add(Catmull(a, b, c, d, step / (float)steps));
                }
                samples.Add(knots[knots.Length - 1]);
                Points = samples.ToArray();
                Metres = new float[Points.Length];
                Vector2 min = Points[0], max = min;
                for (int i = 1; i < Points.Length; i++)
                {
                    Metres[i] = Metres[i - 1] + Vector2.Distance(Points[i - 1], Points[i]);
                    min = Vector2.Min(min, Points[i]);
                    max = Vector2.Max(max, Points[i]);
                }
                bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }

            internal Vector2 At(float distance)
            {
                distance = Mathf.Clamp(distance, 0f, Metres[Metres.Length - 1]);
                int index = Array.BinarySearch(Metres, distance);
                if (index >= 0)
                    return Points[index];
                index = ~index;
                return Vector2.Lerp(Points[index - 1], Points[index],
                    Mathf.InverseLerp(Metres[index - 1], Metres[index], distance));
            }

            internal float DistanceAtX(float x)
            {
                for (int i=1;i<Points.Length;i++)
                    if (x<=Points[i].x)
                        return Mathf.Lerp(Metres[i-1],Metres[i],Mathf.InverseLerp(Points[i-1].x,Points[i].x,x));
                return Metres[Metres.Length-1];
            }

            internal bool Near(Vector2 point, float radius)
            {
                if (point.x < bounds.xMin - radius || point.x > bounds.xMax + radius
                    || point.y < bounds.yMin - radius || point.y > bounds.yMax + radius)
                    return false;
                float squared = radius * radius;
                for (int i = 1; i < Points.Length; i++)
                {
                    Vector2 a = Points[i - 1], b = Points[i];
                    if ((point.x - a.x > radius && point.x - b.x > radius)
                        || (a.x - point.x > radius && b.x - point.x > radius)
                        || (point.y - a.y > radius && point.y - b.y > radius)
                        || (a.y - point.y > radius && b.y - point.y > radius))
                        continue;
                    if (SegmentDistanceSquared(point, a, b) < squared)
                        return true;
                }
                return false;
            }
        }
    }
}
