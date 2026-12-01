using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WheatHarvest
{
    internal sealed class WheatField
    {
        private const float ChunkSpan = 12f;
        private const float DrawRange = 78f;
        private const float CacheRange = 109f;
        private readonly int id;
        private readonly FieldLayout layout;
        private readonly Transform parent;
        private readonly Material stubbleMaterial;
        private readonly CropCoverage coverage;
        private readonly FarmState farm;
        private readonly Dictionary<Vector2Int, Chunk> chunks = new Dictionary<Vector2Int, Chunk>();
        private readonly List<Chunk> loaded = new List<Chunk>();
        private readonly MeshDraft scratch = new MeshDraft();

        private sealed class Chunk
        {
            internal readonly List<int> plants = new List<int>();
            internal Matrix4x4[] placements;
            internal Matrix4x4[][] stands, flattened;
            internal int[] standingCount, flattenedCount;
            internal Mesh mesh;
            internal GameObject stubble;
            internal Bounds bounds;
            internal bool hasCleared;
        }

        internal WheatField(Transform parent, Material material, CropCoverage coverage, FarmState farm, int id)
        {
            this.parent = parent;
            this.coverage = coverage;
            stubbleMaterial = material;
            this.farm = farm;
            this.id = id;
            layout = FieldLayout.Plots[id];
            Vector2[] plants = layout.Plants;
            for (int i = 0; i < plants.Length; i++)
            {
                Vector2 point = plants[i];
                Vector2Int index = Key(point.x, point.y);
                if (!chunks.TryGetValue(index, out Chunk area))
                {
                    float x = (index.x + .5f) * ChunkSpan, z = (index.y + .5f) * ChunkSpan;
                    area = new Chunk { bounds = new Bounds(FarmLandscape.OnGround(new Vector3(x, 0f, z), .65f),
                        new Vector3(ChunkSpan + 2.2f, 7f, ChunkSpan + 2.2f)) };
                    chunks.Add(index, area);
                }
                area.plants.Add(i);
            }
        }

        private void Load(Chunk area)
        {
            int count = area.plants.Count;
            area.placements = new Matrix4x4[count];
            for (int i = 0; i < count; i++)
                area.placements[i] = SiteTransform(layout.CanopySites[area.plants[i]], layout.Spacing, area.plants[i], id);
            area.stands = new Matrix4x4[WheatCanopy.Varieties][];
            area.flattened = new Matrix4x4[WheatCanopy.Varieties][];
            area.standingCount = new int[WheatCanopy.Varieties];
            area.flattenedCount = new int[WheatCanopy.Varieties];
            for (int variety = 0; variety < WheatCanopy.Varieties; variety++)
            {
                area.stands[variety] = new Matrix4x4[count * 2];
                area.flattened[variety] = new Matrix4x4[count * 2];
            }
            Rebuild(area);
            loaded.Add(area);
        }

        private static void Unload(Chunk chunk)
        {
            if (chunk.stubble != null)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(chunk.mesh);
                    UnityEngine.Object.Destroy(chunk.stubble);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(chunk.mesh);
                    UnityEngine.Object.DestroyImmediate(chunk.stubble);
                }
            }
            chunk.stubble = null;
            chunk.mesh = null;
            chunk.placements = null;
            chunk.stands = chunk.flattened = null;
            chunk.standingCount = chunk.flattenedCount = null;
        }

        private static Matrix4x4 SiteTransform(Vector2 site, Vector2 spacing, int index, int field)
        {
            float y = FarmLandscape.Height(site.x, site.y) + .014f;
            float riseX = (FarmLandscape.Height(site.x + .35f, site.y) - FarmLandscape.Height(site.x - .35f, site.y)) / .70f;
            float riseZ = (FarmLandscape.Height(site.x, site.y + .35f) - FarmLandscape.Height(site.x, site.y - .35f)) / .70f;
            float turn = (index & 1) * 180f + (Noise(index, 211) - .5f) * 14f;
            float height = .93f + Noise(index, 212) * .155f + (field == 1 ? .035f : 0f);
            Matrix4x4 transform = Matrix4x4.TRS(new Vector3(site.x, y, site.y), Quaternion.Euler(0, turn, 0),
                new Vector3(spacing.x * 1.09f, height, spacing.y * 1.09f));
            transform.m10 = riseX * transform.m00 + riseZ * transform.m20;
            transform.m12 = riseX * transform.m02 + riseZ * transform.m22;
            return transform;
        }

        private static Vector2Int Key(float x, float z) =>
            new Vector2Int(Mathf.FloorToInt(x / ChunkSpan), Mathf.FloorToInt(z / ChunkSpan));

        internal static float Noise(int index, int salt)
        {
            unchecked
            {
                uint value = (uint)(index * 0x45d9f3b + salt * 0x1b873593);
                value = (value ^ (value >> 16)) * 0x45d9f3b;
                value = (value ^ (value >> 16)) * 0x45d9f3b;
                return ((value ^ (value >> 16)) & 0x00ffffff) / 16777215f;
            }
        }

        internal int Gather(Vector3 point, bool preview)
        {
            if (!farm.PlotOpen(id) || !farm.CanGather)
                return 0;
            const float reach = .73f, chunkMargin = .34f, pileRadius = reach + .38f;
            Vector2 near = new Vector2(point.x, point.z);
            Vector2Int first = Key(point.x - reach - chunkMargin, point.z - reach - chunkMargin);
            Vector2Int last = Key(point.x + reach + chunkMargin, point.z + reach + chunkMargin);
            byte[] state = farm.Plot(id);
            float closest = reach * reach;
            int pile = -1;
            Chunk pileChunk = null;
            for (int row = first.y; row <= last.y; row++)
            for (int column = first.x; column <= last.x; column++)
            {
                if (!chunks.TryGetValue(new Vector2Int(column, row), out Chunk chunk))
                    continue;
                foreach (int i in chunk.plants)
                {
                    if ((layout.CanopySites[i] - near).sqrMagnitude > pileRadius * pileRadius
                        || FarmState.CountCells(state[i], Crop.Cut) == 0)
                        continue;
                    Matrix4x4 placement = SiteTransform(layout.CanopySites[i], layout.Spacing, i, id);
                    for (int cell = 0; cell < FarmState.CellsPerSite; cell++)
                    {
                        if (FarmState.Cell(state[i], cell) != Crop.Cut)
                            continue;
                        Vector3 center = placement.MultiplyPoint3x4(CellOffset(cell));
                        float distance = (new Vector2(center.x, center.z) - near).sqrMagnitude;
                        if (distance > closest)
                            continue;
                        if (preview)
                            return 1;
                        closest = distance;
                        pile = i;
                        pileChunk = chunk;
                    }
                }
            }
            if (pileChunk == null)
                return 0;

            int gathered = 0;
            for (int cell = 0; cell < FarmState.CellsPerSite; cell++)
                if (farm.Gather(id, pile, cell))
                    gathered++;
            if (pileChunk.placements != null)
                Rebuild(pileChunk);
            return gathered;
        }

        internal bool HasStandingNear(Vector3 origin)
        {
            const float radius = 2.4f;
            Vector2 point = new Vector2(origin.x, origin.z);
            Vector2Int first = Key(origin.x - radius, origin.z - radius);
            Vector2Int last = Key(origin.x + radius, origin.z + radius);
            byte[] state = farm.Plot(id);
            for (int row = first.y; row <= last.y; row++)
            for (int column = first.x; column <= last.x; column++)
            {
                if (!chunks.TryGetValue(new Vector2Int(column, row), out Chunk chunk))
                    continue;
                foreach (int i in chunk.plants)
                    if ((layout.CanopySites[i] - point).sqrMagnitude <= radius * radius
                        && FarmState.CountCells(state[i], Crop.Standing) > 0)
                        return true;
            }
            return false;
        }

        internal int Cut(HarvestStroke stroke, bool loadTrailer)
        {
            if (!farm.PlotOpen(id))
                return 0;
            const float radius = 2.2f;
            Vector3 origin = stroke.Origin;
            byte[] state = farm.Plot(id);
            int count = 0;
            Vector2 near = new Vector2(origin.x, origin.z);
            Vector2Int first = Key(origin.x - radius - .34f, origin.z - radius - .34f);
            Vector2Int last = Key(origin.x + radius + .34f, origin.z + radius + .34f);
            for (int row = first.y; row <= last.y; row++)
            for (int column = first.x; column <= last.x; column++)
            {
                if (!chunks.TryGetValue(new Vector2Int(column, row), out Chunk chunk))
                    continue;
                bool changed = false;
                foreach (int i in chunk.plants)
                {
                    if ((layout.CanopySites[i] - near).sqrMagnitude > (radius + .38f) * (radius + .38f))
                        continue;
                    bool cutSite = false;
                    Matrix4x4 placement = SiteTransform(layout.CanopySites[i], layout.Spacing, i, id);
                    for (int cell = 0; cell < FarmState.CellsPerSite; cell++)
                    {
                        if (FarmState.Cell(state[i], cell) != Crop.Standing)
                            continue;
                        Vector3 center = placement.MultiplyPoint3x4(CellOffset(cell));
                        Vector2 point = new Vector2(center.x, center.z);
                        if (!stroke.Covers(point) || !farm.Cut(id, i, cell))
                            continue;
                        if (loadTrailer && farm.progress.CanFillTrailer)
                            farm.Gather(id, i, cell, toTrailer: true);
                        cutSite = true;
                        changed = true;
                        count++;
                    }
                    if (cutSite)
                        coverage.SetStanding(id, i, (byte)FarmState.CountCells(state[i], Crop.Standing));
                }
                if (changed && chunk.placements != null)
                    Rebuild(chunk);
            }
            return count;
        }

        private static Vector3 CellOffset(int cell) =>
            new Vector3((cell & 1) == 0 ? -.25f : .25f, 0f, (cell & 2) == 0 ? -.25f : .25f);

        internal void Draw(CommandBuffer commands, WheatCanopy canopy, Vector3 eye, Plane[] frustum)
        {
            Material material = canopy.Finish(id, farm.PlotOpen(id));
            for (int i = loaded.Count - 1; i >= 0; i--)
            {
                if (loaded[i].bounds.SqrDistance(eye) <= CacheRange * CacheRange)
                    continue;
                Unload(loaded[i]);
                loaded.RemoveAt(i);
            }
            Vector2Int first = Key(eye.x - DrawRange, eye.z - DrawRange);
            Vector2Int last = Key(eye.x + DrawRange, eye.z + DrawRange);
            for (int row = first.y; row <= last.y; row++)
            for (int column = first.x; column <= last.x; column++)
            {
                if (!chunks.TryGetValue(new Vector2Int(column, row), out Chunk chunk)
                    || !GeometryUtility.TestPlanesAABB(frustum, chunk.bounds))
                    continue;
                float distance = chunk.bounds.SqrDistance(eye);
                if (distance > DrawRange * DrawRange)
                    continue;
                if (chunk.placements == null)
                    Load(chunk);
                int detail = distance < 10 * 10 ? 2 : distance < 32 * 32 ? 1 : 0;
                for (int variety = 0; variety < WheatCanopy.Varieties; variety++)
                {
                    int count = chunk.standingCount[variety];
                    if (count > 0)
                        commands.DrawMeshInstanced(canopy.Stand(detail, variety), 0, material, 0, chunk.stands[variety], count);
                    count = chunk.flattenedCount[variety];
                    if (count > 0)
                        commands.DrawMeshInstanced(canopy.Fallen(detail, variety), 0, material, 0, chunk.flattened[variety], count);
                }
            }
        }

        internal void FinishSowing()
        {
            coverage.Refresh(id, farm.Plot(id));
            foreach (Chunk chunk in loaded)
                if (chunk.hasCleared)
                    Rebuild(chunk);
        }

        private void Rebuild(Chunk chunk)
        {
            scratch.Clear();
            byte[] state = farm.Plot(id);
            Array.Clear(chunk.standingCount, 0, chunk.standingCount.Length);
            Array.Clear(chunk.flattenedCount, 0, chunk.flattenedCount.Length);
            chunk.hasCleared = false;
            bool hasStubble = false;
            for (int i = 0; i < chunk.plants.Count; i++)
            {
                int index = chunk.plants[i];
                Matrix4x4 transform = chunk.placements[i];
                int variety = Mathf.Min(WheatCanopy.Varieties - 1, (int)(Noise(index, 213) * WheatCanopy.Varieties));
                byte crop = state[index];
                for (int cell = 0; cell < FarmState.CellsPerSite; cell++)
                {
                    Crop part = FarmState.Cell(crop, cell);
                    int variation = (variety + cell) % WheatCanopy.Varieties;
                    Matrix4x4 local = transform * Matrix4x4.Translate(CellOffset(cell));
                    switch (part)
                    {
                        case Crop.Standing:
                            chunk.stands[variation][chunk.standingCount[variation]++] = local;
                            break;
                        case Crop.Cut:
                            chunk.flattened[variation][chunk.flattenedCount[variation]++] = local;
                            break;
                        case Crop.Collected:
                            chunk.hasCleared = true;
                            break;
                    }
                    if (part != Crop.Standing)
                    {
                        hasStubble = true;
                        Stubble(scratch, local, index * 4 + cell);
                    }
                }
            }
            if (hasStubble && chunk.mesh == null)
            {
                chunk.stubble = new GameObject("Wheat stubble");
                chunk.stubble.transform.SetParent(parent, false);
                chunk.mesh = new Mesh { name = "Stubble" };
                chunk.mesh.MarkDynamic();
                chunk.stubble.AddComponent<MeshFilter>().sharedMesh = chunk.mesh;
                MeshRenderer renderer = chunk.stubble.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = stubbleMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (chunk.mesh != null)
            {
                scratch.Write(chunk.mesh);
                chunk.stubble.SetActive(hasStubble);
            }
        }

        private static void Stubble(MeshDraft draft, Matrix4x4 plot, int seed)
        {
            Color straw = new Color(.70f, .55f, .30f);
            for (int i = 0; i < 15; i++)
            {
                int key = seed * 37 + i;
                float x = (((i % 5 + .5f) + (Noise(key, 12) - .5f) * .81f) / 5f - .5f) * .50f;
                float z = (((i / 5 + .5f) + (Noise(key, 13) - .5f) * .81f) / 3f - .5f) * .50f;
                Vector3 root = new Vector3(x, .007f, z);
                float y = .038f + Noise(key, 14) * .072f;
                Color tint = straw * (.82f + Noise(key, 15) * .23f);
                float turn = Noise(key, 16) * Mathf.PI * 2f;
                Vector3 axis = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                Vector3 offset = Vector3.Cross(Vector3.up, axis) * (.0037f + Noise(key, 17) * .0013f);
                Vector3 top = root + Vector3.up * y + axis * (y * .12f);
                Vector3 a = plot.MultiplyPoint3x4(root - offset), b = plot.MultiplyPoint3x4(root + offset);
                Vector3 c = plot.MultiplyPoint3x4(top + offset * .79f), d = plot.MultiplyPoint3x4(top - offset * .79f);
                draft.Quad(a, b, c, d, tint * .74f, tint * .74f, tint, tint);
            }
        }
    }
}
