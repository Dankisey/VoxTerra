using System;
using System.Collections.Generic;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World.Chunks;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{
    /// <summary>
    /// Половина конвейера, которая строит граф связности для чанков вокруг серверных центров.
    /// </summary>
    /// <remarks>
    /// <b>Задание никогда не ждут.</b> <c>Complete()</c> зовётся только после <c>IsCompleted</c>.
    ///
    /// Чанк строится, только когда прогружены все двадцать шесть соседей: переходы ищутся через границу,
    /// а нерезидентный сосед отвечает камнем, и переход в него потерялся бы. Поэтому крайнее кольцо
    /// серверного радиуса без графа — поиск пути там идёт без него.
    ///
    /// Пока бежит задание, хранилище менять нельзя: <see cref="RunningJobCount"/> входит в условие
    /// безопасной правки у <see cref="WorldService"/>, а занятый чанк не выгружается.
    /// </remarks>
    public sealed class ChunkPathGraphPipeline : IDisposable
    {
        private readonly ChunkStore _store;
        private readonly BlockPropertyTables _blockProperties;
        private readonly ChunkResidencyPolicy _policy;
        private readonly PathGraph _graph;
        private readonly int _jobsPerFrame;
        private readonly int _slotLimit;
        private readonly List<int3> _queue = new List<int3>();
        private readonly List<RunningBuild> _runningBuilds = new List<RunningBuild>();
        private readonly List<PathGraphBuildSlot> _freeSlots = new List<PathGraphBuildSlot>();
        private readonly List<PathGraphBuildSlot> _allSlots = new List<PathGraphBuildSlot>();

        public ChunkPathGraphPipeline(
            ChunkStore store,
            BlockPropertyTables blockProperties,
            ChunkResidencyPolicy policy,
            PathGraph graph,
            int jobsPerFrame,
            int slotLimit
        )
        {
            _store = store;
            _blockProperties = blockProperties;
            _policy = policy;
            _graph = graph;
            _jobsPerFrame = jobsPerFrame;
            _slotLimit = slotLimit;
        }

        public int RunningJobCount => _runningBuilds.Count;

        public bool IsBuilding(int3 chunkCoordinate)
        {
            for (int index = 0; index < _runningBuilds.Count; index++)
            {
                if (math.all(_runningBuilds[index].Chunk == chunkCoordinate))
                    return true;
            }

            return false;
        }

        public void RefillQueue(IReadOnlyList<ChunkRequest> requests)
        {
            _queue.Clear();

            for (int index = 0; index < requests.Count; index++)
            {
                ChunkRequest request = requests[index];

                if (request.NeedsPathGraph && _graph.IsBuilt(request.Coordinate) == false)
                    _queue.Add(request.Coordinate);
            }
        }

        /// <summary>Кладёт в граф постройки законченных заданий; ненужные больше чанки выбрасываются.</summary>
        public void CollectFinished()
        {
            for (int index = _runningBuilds.Count - 1; index >= 0; index--)
            {
                RunningBuild build = _runningBuilds[index];

                if (build.Handle.IsCompleted == false)
                    continue;

                build.Handle.Complete();
                _runningBuilds.RemoveAt(index);

                if (IsWanted(build.Chunk))
                    build.Slot.ApplyTo(_graph, build.Chunk);

                _freeSlots.Add(build.Slot);
            }
        }

        public void ScheduleQueued()
        {
            if (_queue.Count == 0)
                return;

            int budget = _jobsPerFrame;
            int keptCount = 0;

            for (int read = 0; read < _queue.Count; read++)
            {
                int3 coordinate = _queue[read];
                bool isStillNeeded = IsWanted(coordinate) && _graph.IsBuilt(coordinate) == false;

                if (isStillNeeded == false)
                    continue;

                if (budget > 0 && TryStart(coordinate))
                {
                    budget--;

                    continue;
                }

                _queue[keptCount] = coordinate;
                keptCount++;
            }

            _queue.RemoveRange(keptCount, _queue.Count - keptCount);
        }

        /// <summary>Чанк выгружен: его области и переходы уходят из графа.</summary>
        public void Forget(int3 chunkCoordinate)
        {
            _graph.Remove(chunkCoordinate);
        }

        public void CompleteRunningJobs()
        {
            for (int index = 0; index < _runningBuilds.Count; index++)
            {
                _runningBuilds[index].Handle.Complete();
                _freeSlots.Add(_runningBuilds[index].Slot);
            }

            _runningBuilds.Clear();
        }

        public void Dispose()
        {
            CompleteRunningJobs();

            foreach (PathGraphBuildSlot slot in _allSlots)
                slot.Dispose();

            _allSlots.Clear();
            _freeSlots.Clear();
        }

        private bool IsWanted(int3 chunkCoordinate)
        {
            return _policy.TryGet(chunkCoordinate, out ChunkRequest request) && request.NeedsPathGraph;
        }

        private bool TryStart(int3 chunkCoordinate)
        {
            bool canStart = _store.IsResident(chunkCoordinate)
                && IsBuilding(chunkCoordinate) == false
                && AreNeighboursResident(chunkCoordinate);

            if (canStart == false || TryTakeSlot(out PathGraphBuildSlot slot) == false)
                return false;

            ChunkBlockReader blocks = new ChunkBlockReader(_store.CreateView(), _blockProperties.IsSolid);
            JobHandle handle = slot.CreateJob(blocks, chunkCoordinate).Schedule();
            _runningBuilds.Add(new RunningBuild(chunkCoordinate, handle, slot));

            return true;
        }

        private bool TryTakeSlot(out PathGraphBuildSlot slot)
        {
            if (_freeSlots.Count > 0)
            {
                slot = _freeSlots[_freeSlots.Count - 1];
                _freeSlots.RemoveAt(_freeSlots.Count - 1);

                return true;
            }

            if (_allSlots.Count < _slotLimit)
            {
                slot = new PathGraphBuildSlot(_graph.BodyClasses);
                _allSlots.Add(slot);

                return true;
            }

            slot = null;

            return false;
        }

        /// <remarks>Соседи за пределами мира по вертикали считаются готовыми, как у мешей.</remarks>
        private bool AreNeighboursResident(int3 chunkCoordinate)
        {
            for (int index = 0; index < ChunkNeighbours.COUNT; index++)
            {
                int3 neighbour = chunkCoordinate + ChunkNeighbours.OffsetOf(index);
                bool isOutsideWorld = neighbour.y < 0 || neighbour.y >= WorldConstants.WORLD_HEIGHT_CHUNKS;

                if (isOutsideWorld)
                    continue;

                if (_store.IsResident(neighbour) == false)
                    return false;
            }

            return true;
        }

        private readonly struct RunningBuild
        {
            public readonly int3 Chunk;
            public readonly JobHandle Handle;
            public readonly PathGraphBuildSlot Slot;

            public RunningBuild(int3 chunk, JobHandle handle, PathGraphBuildSlot slot)
            {
                Chunk = chunk;
                Handle = handle;
                Slot = slot;
            }
        }
    }
}
