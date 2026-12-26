using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>The trees a terrain draws itself: no renderer stands for them, so each is an instance of its prefab's finest level.</summary>
public unsafe sealed partial class BasisExternalRayScene
{
    private struct Tree
    {
        public float3 position;
        public float width, height, rotation;
        public int prototype;
    }

    private struct TreePart
    {
        public float4x4 local;
        public uint mesh, materialBase, mask, flags;
    }

    private sealed class TreePartRecord
    {
        public RendererRecord record;
        public Matrix4x4 local;
        public PoolEntry[] entries = Array.Empty<PoolEntry>();
    }

    private sealed class TreeSet
    {
        public Terrain terrain;
        public TerrainData data;
        public Vector3 origin;
        public int read;
        public bool drawn, listed;
        public NativeArray<Tree> trees, next;
        public NativeArray<int2> ranges;
        public NativeArray<TreePart> parts;
        public TreePartRecord[] records = Array.Empty<TreePartRecord>();
    }

    private const int MaxTreeInstances = 8192, TreesReadPerFrame = 4096, TreeBins = 64;
    private const float TreeRepickDistance = 4f;
    private readonly List<TreeSet> treeSets = new List<TreeSet>();
    private readonly List<Terrain> terrainScratch = new List<Terrain>();
    private NativeArray<BasisExternalRayInstance> treeInstances;
    private NativeArray<int> treeCounts;
    private int treeCount;
    private bool treesStale;
    private Vector3 treesPickedAt;

    private void ScanTerrains()
    {
        Terrain.GetActiveTerrains(terrainScratch);
        foreach (TreeSet set in treeSets) { set.listed = false; }
        foreach (Terrain terrain in terrainScratch)
        {
            TerrainData data = terrain.terrainData;
            if (data == null || (trackedMask & (1 << terrain.gameObject.layer)) == 0) { continue; }
            TreeSet set = null;
            foreach (TreeSet known in treeSets) { if (ReferenceEquals(known.terrain, terrain) && ReferenceEquals(known.data, data)) { set = known; break; } }
            int count = data.treeInstanceCount;
            if (set == null)
            {
                if (count == 0) { continue; }
                set = new TreeSet { terrain = terrain, data = data, origin = terrain.transform.position };
                treeSets.Add(set);
            }
            set.listed = true;
            int held = set.next.IsCreated ? set.next.Length : set.trees.IsCreated ? set.trees.Length : 0;
            if (held != count) { ReadTreesAgain(set, count); }
        }
        terrainScratch.Clear();
        for (int i = treeSets.Count - 1; i >= 0; i--)
        {
            if (treeSets[i].listed) { continue; }
            MarkTrees(treeSets[i]);
            DisposeTrees(treeSets[i]);
            treeSets.RemoveAt(i);
            treesStale = true;
        }
    }

    private void ReadTreesAgain(TreeSet set, int count)
    {
        if (set.next.IsCreated) { set.next.Dispose(); }
        set.next = new NativeArray<Tree>(count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
        set.read = 0;
    }

    private void ReadTreeParts(TreeSet set)
    {
        TreePrototype[] prototypes = set.data.treePrototypes;
        NativeArray<int2> ranges = new NativeArray<int2>(Mathf.Max(prototypes.Length, 1), Allocator.Persistent);
        List<TreePartRecord> records = new List<TreePartRecord>();
        for (int p = 0; p < prototypes.Length; p++)
        {
            int first = records.Count;
            GameObject prefab = prototypes[p].prefab;
            if (prefab != null)
            {
                // The terrain leaves out where the prefab's root stands and how it is turned, and keeps its scale.
                Transform root = prefab.transform;
                Matrix4x4 toTree = Matrix4x4.TRS(root.position, root.rotation, Vector3.one).inverse;
                LOD[] levels = prefab.TryGetComponent(out LODGroup group) ? group.GetLODs() : null;
                if (levels != null && levels.Length > 0) { foreach (Renderer r in levels[0].renderers) { AddTreePart(records, r, toTree); } }
                else if (prefab.TryGetComponent(out MeshRenderer own)) { AddTreePart(records, own, toTree); }
            }
            ranges[p] = new int2(first, records.Count - first);
        }
        if (set.ranges.IsCreated) { set.ranges.Dispose(); }
        if (set.parts.IsCreated) { set.parts.Dispose(); }
        set.ranges = ranges;
        set.records = records.ToArray();
        set.parts = new NativeArray<TreePart>(Mathf.Max(set.records.Length, 1), Allocator.Persistent);
    }

    private void AddTreePart(List<TreePartRecord> records, Renderer renderer, in Matrix4x4 toTree)
    {
        if (renderer is not MeshRenderer || !renderer.enabled) { return; }
        RendererRecord record = new RendererRecord { renderer = renderer, transform = renderer.transform, gameObject = renderer.gameObject, phase = nextPhase++ };
        records.Add(new TreePartRecord { record = record, local = toTree * renderer.transform.localToWorldMatrix });
    }

    private void MarkTrees(TreeSet set)
    {
        if (!set.drawn || set.data == null) { return; }
        Bounds bounds = set.data.bounds;
        MarkDirty(set.origin + bounds.center, bounds.extents.magnitude + 20f);
    }

    /// <summary>Reads on in the lists of trees and writes the materials their prefabs share, ahead of every other so that their places stay.</summary>
    private uint PrepareTrees(BasisExternalRayMaterial* materials)
    {
        uint materialCount = 0;
        int budget = TreesReadPerFrame;
        foreach (TreeSet set in treeSets)
        {
            bool alive = set.terrain != null && set.data != null;
            if (alive && set.next.IsCreated)
            {
                if (set.data.treeInstanceCount != set.next.Length) { ReadTreesAgain(set, set.data.treeInstanceCount); }
                Vector3 size = set.data.size;
                for (; set.read < set.next.Length && budget > 0; budget--)
                {
                    TreeInstance tree = set.data.GetTreeInstance(set.read);
                    set.next[set.read++] = new Tree { position = Vector3.Scale(tree.position, size), width = tree.widthScale, height = tree.heightScale, rotation = tree.rotation, prototype = tree.prototypeIndex };
                }
                if (set.read == set.next.Length)
                {
                    ReadTreeParts(set);
                    if (set.trees.IsCreated) { set.trees.Dispose(); }
                    set.trees = set.next;
                    set.next = default;
                    MarkTrees(set);
                    treesStale = true;
                }
            }
            bool drawn = alive && set.trees.IsCreated && set.terrain.isActiveAndEnabled && set.terrain.drawTreesAndFoliage;
            Vector3 origin = alive ? set.terrain.transform.position : set.origin;
            if (drawn != set.drawn || origin != set.origin)
            {
                MarkTrees(set);
                set.drawn = drawn;
                set.origin = origin;
                MarkTrees(set);
                treesStale = true;
            }
            if (!drawn) { continue; }
            for (int i = 0; i < set.records.Length; i++) { PrepareTreePart(set, i, materials, ref materialCount); }
        }
        return materialCount;
    }

    private void PrepareTreePart(TreeSet set, int index, BasisExternalRayMaterial* materials, ref uint materialCount)
    {
        TreePartRecord part = set.records[index];
        RendererRecord record = part.record;
        TreePart state = set.parts[index];
        uint mesh = 0;
        if (record.renderer != null)
        {
            if (record.stale || record.mesh == null || record.mesh.released || ((frameCount + record.phase) & RefreshMask) == 0)
            {
                record.renderer.GetSharedMaterials(materialScratch);
                record.mesh = MeshFor(record);
                if (record.mesh != null)
                {
                    if (part.entries.Length != record.mesh.submeshFlags.Length) { part.entries = new PoolEntry[record.mesh.submeshFlags.Length]; }
                    int misses = textureMisses;
                    fixed (PoolEntry* entries = part.entries) { ReadSubmeshes(record, entries, false, 1f); }
                    record.stale = textureMisses != misses;
                }
            }
            if (record.mesh != null)
            {
                record.mesh.lastSeen = frameCount;
                if (UploadMesh(record.mesh)) { mesh = record.mesh.id; }
            }
        }
        if (materialCount + part.entries.Length > BasisExternalRayTracer.MaxMaterials / 2) { mesh = 0; }
        bool noShadow = mesh != 0 && record.renderer.shadowCastingMode == ShadowCastingMode.Off;
        TreePart now = new TreePart
        {
            local = part.local, mesh = mesh, materialBase = materialCount,
            mask = (noShadow ? BasisExternalRayTracer.MaskWorld : BasisExternalRayTracer.MaskWorldCaster) | BasisExternalRayTracer.MaskDynamic,
            flags = (noShadow ? BasisExternalRayTracer.InstanceNoShadow : 0u) | BasisExternalRayTracer.InstanceDynamic,
        };
        if (now.mesh != state.mesh || now.materialBase != state.materialBase || now.flags != state.flags)
        {
            if (state.mesh == 0u) { MarkTrees(set); }
            set.parts[index] = now;
            treesStale = true;
        }
        if (mesh == 0) { return; }
        foreach (PoolEntry entry in part.entries) { materials[materialCount++] = entry.material; }
    }

    private uint PlaceTrees(BasisExternalRayInstance* target, int room, Vector3 viewer, float reach)
    {
        if (treeSets.Count == 0) { treeCount = 0; return 0; }
        if (treesStale || (viewer - treesPickedAt).sqrMagnitude > TreeRepickDistance * TreeRepickDistance) { PickTrees(viewer, reach + TreeRepickDistance); }
        int count = Mathf.Min(treeCount, room);
        if (count > 0) { UnsafeUtility.MemCpy(target, treeInstances.GetUnsafeReadOnlyPtr(), (long)count * sizeof(BasisExternalRayInstance)); }
        return (uint)Mathf.Max(count, 0);
    }

    /// <summary>Takes the trees a traced ray can reach, and the nearest of them where they are more than fit.</summary>
    private void PickTrees(Vector3 viewer, float reach)
    {
        if (!treeInstances.IsCreated) { treeInstances = new NativeArray<BasisExternalRayInstance>(MaxTreeInstances, Allocator.Persistent); }
        if (!treeCounts.IsCreated) { treeCounts = new NativeArray<int>(TreeBins + 1, Allocator.Persistent); }
        for (int i = 0; i < treeCounts.Length; i++) { treeCounts[i] = 0; }
        for (int pass = 0; pass < 2; pass++)
        {
            foreach (TreeSet set in treeSets)
            {
                if (!set.drawn) { continue; }
                new PickTreesJob { Trees = set.trees, Ranges = set.ranges, Parts = set.parts, Counts = treeCounts, Instances = treeInstances, Origin = set.origin, Viewer = viewer, Reach = reach, Counting = pass == 0 }.Run();
            }
            if (pass > 0) { break; }
            int total = 0;
            for (int bin = 0; bin < TreeBins; bin++)
            {
                total += treeCounts[bin];
                if (total <= MaxTreeInstances) { continue; }
                reach *= Mathf.Sqrt(Mathf.Max(bin, 1) / (float)TreeBins);
                break;
            }
        }
        treeCount = treeCounts[TreeBins];
        treesPickedAt = viewer;
        treesStale = false;
    }

    [BurstCompile]
    private struct PickTreesJob : IJob
    {
        [ReadOnly] public NativeArray<Tree> Trees;
        [ReadOnly] public NativeArray<int2> Ranges;
        [ReadOnly] public NativeArray<TreePart> Parts;
        public NativeArray<int> Counts;
        public NativeArray<BasisExternalRayInstance> Instances;
        public float3 Origin, Viewer;
        public float Reach;
        public bool Counting;

        public void Execute()
        {
            float limit = Reach * Reach;
            int count = Counts[TreeBins];
            for (int i = 0; i < Trees.Length; i++)
            {
                Tree tree = Trees[i];
                float3 position = Origin + tree.position;
                float distance = math.lengthsq(position - Viewer);
                if (distance >= limit || tree.prototype < 0 || tree.prototype >= Ranges.Length) { continue; }
                int2 range = Ranges[tree.prototype];
                float4x4 placed = Counting ? default : float4x4.TRS(position, quaternion.RotateY(tree.rotation), new float3(tree.width, tree.height, tree.width));
                for (int p = range.x; p < range.x + range.y; p++)
                {
                    TreePart part = Parts[p];
                    if (part.mesh == 0u) { continue; }
                    if (Counting) { Counts[math.min((int)(distance / limit * TreeBins), TreeBins - 1)]++; continue; }
                    if (count >= Instances.Length) { break; }
                    float4x4 rows = math.transpose(math.mul(placed, part.local));
                    Instances[count++] = new BasisExternalRayInstance { row0 = rows.c0, row1 = rows.c1, row2 = rows.c2, mesh = part.mesh, materialBase = part.materialBase, mask = part.mask, flags = part.flags, lightmap = -1 };
                }
            }
            Counts[TreeBins] = count;
        }
    }

    private static void DisposeTrees(TreeSet set)
    {
        if (set.trees.IsCreated) { set.trees.Dispose(); }
        if (set.next.IsCreated) { set.next.Dispose(); }
        if (set.ranges.IsCreated) { set.ranges.Dispose(); }
        if (set.parts.IsCreated) { set.parts.Dispose(); }
    }

    private void DisposeTrees()
    {
        foreach (TreeSet set in treeSets) { DisposeTrees(set); }
        treeSets.Clear();
        if (treeInstances.IsCreated) { treeInstances.Dispose(); }
        if (treeCounts.IsCreated) { treeCounts.Dispose(); }
    }
}
