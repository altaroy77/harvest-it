using UnityEngine;

namespace WheatHarvest
{
    internal sealed class CropCoverage
    {
        private const int Resolution = 1024;
        private static readonly Vector4 Rect = new Vector4(-384f, -48f, 832f, 800f);
        private readonly byte[] total = new byte[Resolution * Resolution];
        private readonly byte[] standing = new byte[Resolution * Resolution];
        private readonly Color32[] values = new Color32[Resolution * Resolution];
        private readonly int[][] coordinates = new int[2][];
        private readonly byte[][] alive = new byte[2][];
        private readonly Texture2D texture;
        private Material terrain;
        private bool dirty;

        internal CropCoverage(FarmState state)
        {
            texture = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, true, true)
            {
                name = "Standing crop over the farm",
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int field = 0; field < coordinates.Length; field++)
            {
                Vector2[] sites = FieldLayout.Plots[field].CanopySites;
                coordinates[field] = new int[sites.Length];
                alive[field] = new byte[sites.Length];
                byte[] plot = state.Plot(field);
                for (int i = 0; i < sites.Length; i++)
                {
                    int x = Mathf.Clamp(Mathf.FloorToInt((sites[i].x - Rect.x) * Resolution / Rect.z), 0, Resolution - 1);
                    int z = Mathf.Clamp(Mathf.FloorToInt((sites[i].y - Rect.y) * Resolution / Rect.w), 0, Resolution - 1);
                    int pixel = z * Resolution + x;
                    coordinates[field][i] = pixel;
                    byte present = (byte)FarmState.CountCells(plot[i], Crop.Standing);
                    alive[field][i] = present;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int sample = pixel + dy * Resolution + dx;
                        if ((uint)sample >= values.Length || x + dx < 0 || x + dx >= Resolution)
                            continue;
                        total[sample] += FarmState.CellsPerSite;
                        standing[sample] += present;
                        if (field == 1)
                            values[sample].g = 255;
                    }
                }
            }
            for (int i = 0; i < values.Length; i++)
                if (total[i] != 0)
                    values[i].r = CoverageAt(i);
            dirty = true;
            Upload();
        }

        internal void Bind(Material ground)
        {
            terrain = ground;
            terrain.SetTexture("_StandingCrop", texture);
            terrain.SetVector("_StandingRect", Rect);
        }

        internal void SetRipeness(bool open) => terrain.SetFloat("_UpperRipe", open ? 1f : 0f);

        internal void SetStanding(int field, int index, byte present)
        {
            if (alive[field][index] == present)
                return;
            int change = present - alive[field][index];
            alive[field][index] = present;
            int pixel = coordinates[field][index];
            int x = pixel % Resolution;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int sample = pixel + dy * Resolution + dx;
                if ((uint)sample >= values.Length || x + dx < 0 || x + dx >= Resolution)
                    continue;
                standing[sample] = (byte)(standing[sample] + change);
                values[sample].r = CoverageAt(sample);
            }
            dirty = true;
        }

        private byte CoverageAt(int pixel) => (byte)(255 * standing[pixel] / total[pixel]);

        internal void Refresh(int field, byte[] plot)
        {
            for (int i = 0; i < plot.Length; i++)
                SetStanding(field, i, (byte)FarmState.CountCells(plot[i], Crop.Standing));
        }

        internal void Upload()
        {
            if (!dirty)
                return;
            texture.SetPixelData(values, 0);
            texture.Apply(true, false);
            dirty = false;
        }

        internal void Dispose() => Object.Destroy(texture);
    }
}
