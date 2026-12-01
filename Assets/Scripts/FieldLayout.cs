using System;
using System.Collections.Generic;
using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FieldLayout
    {
        internal static readonly FieldLayout[] Plots = { new FieldLayout(0), new FieldLayout(1) };
        internal static readonly int[] OriginalSizes = { 960, 768 };
        internal readonly Vector2[] Plants;
        internal readonly Vector2[] CanopySites;
        internal readonly int LegacyCount;
        internal Vector2 Spacing => new Vector2(stepX, stepZ);
        private readonly int id, originalColumns;
        private readonly float x, z, stepX, stepZ;
        private readonly FarmPlan.Parcel parcel;

        private FieldLayout(int id)
        {
            this.id = id;
            parcel = FarmPlan.Plots[id];
            originalColumns = id == 0 ? 40 : 32;
            x = id == 0 ? -13.1f : 20.3f;
            z = id == 0 ? 6.1f : 11.6f;
            stepX = id == 0 ? .68f : .78f;
            stepZ = id == 0 ? .76f : .86f;
            List<Vector2> plants = new List<Vector2>();
            List<Vector2> sites = new List<Vector2>();
            HashSet<Vector2Int> existing = new HashSet<Vector2Int>();

            void AddPlant(int row, int column)
            {
                int index = plants.Count;
                Vector2 center = new Vector2(CenterX(row, column), z + row * stepZ);
                Vector2 variation = new Vector2(WheatField.Noise(index, 2) - .5f, WheatField.Noise(index, 3) - .5f);
                plants.Add(center + Vector2.Scale(variation, new Vector2(.42f, .48f)));
                sites.Add(center + variation * .094f);
            }

            for (int row = 0; row < 24; row++)
            for (int column = 0; column < originalColumns; column++)
            {
                existing.Add(new Vector2Int(column, row));
                AddPlant(row, column);
            }

            int legacyRows = id == 0 ? 105 : 70;
            for (int row = 0; row < legacyRows; row++)
            {
                (int start, int end) = LegacyRow(row);
                for (int column = start; column < end; column++)
                    if (existing.Add(new Vector2Int(column, row)))
                        AddPlant(row, column);
            }
            LegacyCount = plants.Count;

            int first = Mathf.CeilToInt((parcel.Min.y + 1.4f - z) / stepZ);
            int last = Mathf.FloorToInt((parcel.Max.y - 1.4f - z) / stepZ);
            for (int row = first; row <= last; row++)
            {
                float height = z + row * stepZ;
                if (!parcel.Scanline(height, out float left, out float right))
                    continue;
                float center = CenterX(row, 0);
                int start = Mathf.CeilToInt((left + 1.35f - center) / stepX);
                int end = Mathf.FloorToInt((right - 1.35f - center) / stepX);
                for (int column = start; column <= end; column++)
                    if (!existing.Contains(new Vector2Int(column, row)))
                        AddPlant(row, column);
            }
            Plants = plants.ToArray();
            CanopySites = sites.ToArray();
        }

        private (int start, int end) LegacyRow(int row)
        {
            if (id == 0)
            {
                int west = Math.Min(43, Math.Max(0, (int)((row - 25) * 1.24)));
                west -= Math.Min(west, Math.Max(0, (row - 89) / 2));
                int east = Math.Min(2, Math.Max(0, row - 23));
                return (-west, originalColumns + east);
            }

            int addition = Math.Min(42, Math.Max(0, row - 2) * 2);
            addition -= Math.Min(addition, Math.Max(0, row - 56));
            return (0, originalColumns + addition);
        }

        private float CenterX(int row, int column) =>
            x + column * stepX + (float)(id == 0 ? Math.Sin(row * .14f) * .48f : Math.Sin(row * .22f) * 1.65f);

        internal bool Contains(Vector2 position, float margin) =>
            parcel.Distance(position, Mathf.Max(1f, margin + .1f)) >= -margin;
    }
}
