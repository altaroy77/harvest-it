using UnityEngine;

namespace WheatHarvest
{
    internal static class WheatGrainAtlas
    {
        private const int SliceWidth = 96;
        private const int Height = 256;
        private const int Width = SliceWidth * 2;
        private static readonly Color Straw = FarmWorld.Hex(0xd9ac62);
        private static readonly Color Honey = FarmWorld.Hex(0xe9c77e);
        private static readonly Color Shade = FarmWorld.Hex(0xb4874b);

        internal static Texture2D Create()
        {
            Color[] pixels = new Color[Width * Height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color(Straw.r, Straw.g, Straw.b, 0f);
            for (int variety = 0; variety < 2; variety++)
                PaintEar(pixels, variety);
            Texture2D atlas = new Texture2D(Width, Height, TextureFormat.RGBA32, true)
            {
                name = "Winter wheat ears",
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 4
            };
            atlas.SetPixels(pixels);
            atlas.Apply(true, true);
            return atlas;
        }

        internal static Vector2 UV(int variety, float across, float up) =>
            new Vector2((variety * SliceWidth + Mathf.Lerp(1.5f, SliceWidth - 1.5f, across)) / Width,
                Mathf.Lerp(1.5f, Height - 1.5f, up) / Height);

        private static void PaintEar(Color[] pixels, int variety)
        {
            float offset = variety * SliceWidth;
            Vector2 Center(float x, float y) => new Vector2(offset + x, y);
            Vector2 start = Center(44f, 4f);
            for (int i = 0; i < 10; i++)
            {
                float t = (i + 1) / 10f;
                Vector2 next = Center(45 + Mathf.Sin(t * 1.6f) * 5.2f, 8 + 154f * t);
                Stroke(pixels, start, next, 2.0f - t * .6f, 1.5f - t * .35f, Straw * .84f);
                start = next;
            }

            for (int i = 0; i < 8; i++)
            for (int side = -1; side <= 1; side += 2)
            {
                int key = variety * 70 + i * 2 + (side + 1) / 2;
                float y = 28f + i * 15f + (side == 1 ? 4.2f : 0f);
                float t = i / 7f;
                float center = 46f + t * 5f;
                float fullness = Mathf.Sin((t * .76f + .1f) * Mathf.PI);
                float x = center + side * (8.2f + fullness * 4.0f);
                float length = .85f + WheatField.Noise(key, 177) * .23f;
                Vector2 tip = Center(x + side * (14f + (1f - t) * 14f), y + (69f + t * 20f) * length);
                Color beard = Color.Lerp(Straw, FarmWorld.Hex(0xe8c584), .45f + t * .37f);
                Stroke(pixels, Center(x + side * 4f, y + 13.5f), tip,
                    variety == 0 ? 1.09f : .91f, .29f, beard);
            }

            for (int i = 0; i < 8; i++)
            for (int side = -1; side <= 1; side += 2)
            {
                int key = variety * 73 + i * 2 + (side + 1) / 2;
                float t = i / 7f;
                float y = 26f + i * 15.8f + (side == 1 ? 4.1f : 0f);
                float fullness = Mathf.Sin((t * .74f + .105f) * Mathf.PI);
                float radius = 6.4f + fullness * 4.9f;
                float length = 11.6f + fullness * 7.3f;
                float x = 46f + t * 5.1f + side * (6.2f + fullness * 4.9f);
                float angle = side * Mathf.Lerp(.57f, .25f, t);
                Color glume = Color.Lerp(Straw, Honey, .14f + WheatField.Noise(key, 179) * .75f);
                Husk(pixels, Center(x, y), radius, length, angle, glume, side);
                Vector2 vein = Center(x + side * radius * .21f, y - length * .53f);
                Vector2 point = Center(x + side * length * .48f, y + length * .87f);
                Stroke(pixels, vein, point, .69f, .29f, Color.Lerp(glume, Honey, .63f));
            }
        }

        private static void Husk(Color[] pixels, Vector2 center, float width, float height, float angle,
            Color color, int side)
        {
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            float extent = Mathf.Max(width, height) * 1.25f;
            for (int y = Mathf.Max(0, Mathf.FloorToInt(center.y - extent));
                 y < Mathf.Min(Height, Mathf.CeilToInt(center.y + extent)); y++)
            for (int x = Mathf.Max(0, Mathf.FloorToInt(center.x - extent));
                 x < Mathf.Min(Width, Mathf.CeilToInt(center.x + extent)); x++)
            {
                float u = (x + .5f - center.x), v = (y + .5f - center.y);
                float up = (u * s + v * c) / height;
                float across = (u * c - v * s) / (width * (1f - .29f * Mathf.Max(0f, up)));
                float radius = across * across + up * up;
                if (radius > 1.11f)
                    continue;
                float relief = Mathf.Sqrt(Mathf.Max(0f, 1f - radius));
                float gleam = Mathf.Clamp01(relief * .82f + across * -.24f + up * .09f);
                float seam = Mathf.Abs(across - side * .11f);
                float crease = 1f - Mathf.SmoothStep(0f, .10f, seam);
                Color shaded = Color.Lerp(Shade, color, .50f + gleam * .50f);
                shaded *= 1f - crease * .068f * (1f - Mathf.Abs(up));
                Mix(pixels, x, y, shaded, Mathf.Clamp01((1.09f - radius) * 7f));
            }
        }

        private static void Stroke(Color[] pixels, Vector2 a, Vector2 b, float start, float end, Color color)
        {
            Vector2 along = b - a;
            float length = along.sqrMagnitude;
            for (int y = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - start - 1f));
                 y < Mathf.Min(Height, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + start + 1f)); y++)
            for (int x = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - start - 1f));
                 x < Mathf.Min(Width, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + start + 1f)); x++)
            {
                Vector2 pixel = new Vector2(x + .5f, y + .5f);
                float t = Mathf.Clamp01(Vector2.Dot(pixel - a, along) / length);
                float distance = (pixel - a - t * along).magnitude;
                float alpha = Mathf.Clamp01(Mathf.Lerp(start, end, t) + .52f - distance);
                Mix(pixels, x, y, color, alpha);
            }
        }

        private static void Mix(Color[] pixels, int x, int y, Color paint, float alpha)
        {
            if (alpha <= 0f)
                return;
            int i = y * Width + x;
            Color previous = pixels[i];
            float newAlpha = alpha + previous.a * (1f - alpha);
            Color blended = Color.Lerp(previous, paint, alpha / newAlpha);
            blended.a = newAlpha;
            pixels[i] = blended;
        }
    }
}
