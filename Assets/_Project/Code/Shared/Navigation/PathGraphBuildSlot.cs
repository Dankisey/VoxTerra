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
        private NativeList<int3> _piecesWithGround = new NativeList<int3>(INITIAL_REGION_CAPACITY, Allocator.Persistent);
        private NativeList<ushort> _pieceLabels = new NativeList<ushort>(INITIAL_CELL_CAPACITY, Allocator.Persistent);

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
                PiecesSeen = _labeledPieces,
                KeyByCell = _keyByCell,
                Sums = _sums,
                LinkIndex = _linkIndex,
                Regions = _regions,
                Links = _links,
                LinkSources = _linkSources,
                LabeledPieces = _piecesWithGround,
                PieceLabels = _pieceLabels
            };
        }

        /// <summary>Кладёт итог постройки в граф. Только после конца задания.</summary>
        public void ApplyTo(PathGraph graph, int3 chunk)
        {
            graph.Apply(chunk, _regions, _links, _linkSources, _piecesWithGround, _pieceLabels);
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
            _piecesWithGround.Dispose();
            _pieceLabels.Dispose();
        }
    }
}
