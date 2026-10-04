using System;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Нативная память одной постройки графа чанка. Переиспользуется, пока идёт сессия.</summary>
    public sealed class PathGraphBuildSlot : IDisposable
    {
        private const int INITIAL_CELL_CAPACITY = 4096;
        private const int INITIAL_REGION_CAPACITY = 256;
        private const int INITIAL_STEP_CAPACITY = 16;

        private NativeHashMap<int3, PathCellFact> _facts = new NativeHashMap<int3, PathCellFact>(INITIAL_CELL_CAPACITY, Allocator.Persistent);
        private NativeArray<int> _parents = new NativeArray<int>(PathGraphLimits.PIECE_VOLUME, Allocator.Persistent);
        private NativeList<PathStep> _regionSteps = new NativeList<PathStep>(INITIAL_STEP_CAPACITY, Allocator.Persistent);
        private NativeList<PathStep> _linkSteps = new NativeList<PathStep>(INITIAL_STEP_CAPACITY, Allocator.Persistent);
        private NativeHashSet<int3> _labeledPieces = new NativeHashSet<int3>(INITIAL_REGION_CAPACITY, Allocator.Persistent);
        private NativeHashMap<int3, int3> _keyByCell = new NativeHashMap<int3, int3>(INITIAL_CELL_CAPACITY, Allocator.Persistent);
        private NativeHashMap<int3, float4> _sums = new NativeHashMap<int3, float4>(INITIAL_REGION_CAPACITY, Allocator.Persistent);
        private NativeHashMap<PathGraphLinkKey, int> _linkIndex = new NativeHashMap<PathGraphLinkKey, int>(INITIAL_REGION_CAPACITY, Allocator.Persistent);
        private NativeList<PathGraphRegion> _regions = new NativeList<PathGraphRegion>(INITIAL_REGION_CAPACITY, Allocator.Persistent);
        private NativeList<PathGraphLink> _links = new NativeList<PathGraphLink>(INITIAL_REGION_CAPACITY, Allocator.Persistent);
        private NativeList<int3> _linkSources = new NativeList<int3>(INITIAL_REGION_CAPACITY, Allocator.Persistent);
        private NativeArray<ushort> _regionIndices = new NativeArray<ushort>(WorldConstants.CHUNK_VOLUME, Allocator.Persistent);
        private NativeArray<byte> _bodyFlags;
        private NativeArray<int> _solidSums;
        private NativeArray<int> _waterSums;
        private readonly NativeArray<PathBodyClass> _bodyClasses;

        /// <param name="bodyClasses">Телосложения графа: память флагов берётся под них. Массив принадлежит графу.</param>
        public PathGraphBuildSlot(NativeArray<PathBodyClass> bodyClasses)
        {
            _bodyClasses = bodyClasses;
            bool hasBodies = bodyClasses.Length > 0;
            _bodyFlags = new NativeArray<byte>(WorldConstants.CHUNK_VOLUME * bodyClasses.Length, Allocator.Persistent);
            _solidSums = new NativeArray<int>(hasBodies ? PathBlockSums.VOLUME : 0, Allocator.Persistent);
            _waterSums = new NativeArray<int>(hasBodies ? PathBlockSums.VOLUME : 0, Allocator.Persistent);
        }

        public PathGraphBuildJob CreateJob(ChunkBlockReader blocks, int3 chunk)
        {
            return new PathGraphBuildJob
            {
                Blocks = blocks,
                Chunk = chunk,
                Facts = _facts,
                Parents = _parents,
                RegionSteps = _regionSteps,
                LinkSteps = _linkSteps,
                LabeledPieces = _labeledPieces,
                KeyByCell = _keyByCell,
                Sums = _sums,
                LinkIndex = _linkIndex,
                Regions = _regions,
                Links = _links,
                LinkSources = _linkSources,
                BodyClasses = _bodyClasses,
                SolidSums = _solidSums,
                WaterSums = _waterSums,
                RegionIndices = _regionIndices,
                BodyFlags = _bodyFlags
            };
        }

        /// <summary>Кладёт итог постройки в граф. Только после конца задания.</summary>
        public void ApplyTo(PathGraph graph, int3 chunk)
        {
            graph.Apply(chunk, _regions, _links, _linkSources, _regionIndices, _bodyFlags);
        }

        public void Dispose()
        {
            _facts.Dispose();
            _parents.Dispose();
            _regionSteps.Dispose();
            _linkSteps.Dispose();
            _labeledPieces.Dispose();
            _keyByCell.Dispose();
            _sums.Dispose();
            _linkIndex.Dispose();
            _regions.Dispose();
            _links.Dispose();
            _linkSources.Dispose();
            _regionIndices.Dispose();
            _bodyFlags.Dispose();
            _solidSums.Dispose();
            _waterSums.Dispose();
        }
    }
}
