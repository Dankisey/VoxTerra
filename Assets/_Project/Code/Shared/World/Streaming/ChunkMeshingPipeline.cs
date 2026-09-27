using System.Collections.Generic;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Meshing;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{
    /// <summary>
    /// Половина конвейера, которая меширует резидентные чанки и выгружает готовую геометрию
    /// в приёмник, укладываясь в бюджет кадра.
    /// </summary>
    /// <remarks>
    /// <b>Задание никогда не ждут.</b> <c>Complete()</c> зовётся только после того, как
    /// <c>IsCompleted</c> сказал «готово»: вызов на бегущем задании блокирует главный поток.
    /// </remarks>
    public sealed class ChunkMeshingPipeline
    {
        private readonly ChunkStore _store;
        private readonly BlockPropertyTables _blockProperties;
        private readonly ChunkResidencyPolicy _policy;
        private readonly ChunkStages _stages;
        private readonly ChunkMeshRegistry _meshes;
        private readonly MeshBufferPool _buffers;
        private readonly int _jobsPerFrame;
        private readonly int _uploadsPerFrame;
        private readonly List<int3> _queue = new List<int3>();
        private readonly List<ChunkJob> _runningJobs = new List<ChunkJob>();
        private readonly List<ChunkJob> _finishedJobs = new List<ChunkJob>();

        public ChunkMeshingPipeline(
            ChunkStore store,
            BlockPropertyTables blockProperties,
            ChunkResidencyPolicy policy,
            ChunkStages stages,
            ChunkMeshRegistry meshes,
            MeshBufferPool buffers,
            int jobsPerFrame,
            int uploadsPerFrame
        )
        {
            _store = store;
            _blockProperties = blockProperties;
            _policy = policy;
            _stages = stages;
            _meshes = meshes;
            _buffers = buffers;
            _jobsPerFrame = jobsPerFrame;
            _uploadsPerFrame = uploadsPerFrame;
        }

        public int RunningJobCount => _runningJobs.Count;

        public void RefillQueue(IReadOnlyList<ChunkRequest> requests)
        {
            _queue.Clear();

            for (int i = 0; i < requests.Count; i++)
            {
                ChunkRequest request = requests[i];

                if (request.NeedsMesh && _meshes.IsUpToDate(request.Coordinate) == false)
                    _queue.Add(request.Coordinate);
            }
        }

        /// <summary>
        /// Ставит на перемеширование всех двадцать шесть соседей пришедшего чанка: они
        /// строились, когда его ещё не было, и подставляли вместо него камень.
        /// </summary>
        /// <remarks>
        /// Соседей 26, а не 6, потому что затенение углов читает и диагональных соседей —
        /// см. <see cref="ChunkNeighbours"/>. Помечается только то, что уже замешировано
        /// или мешируется прямо сейчас, поэтому при обычной прогрузке эта пометка не даёт
        /// ни одного лишнего задания: сосед мешируется позже, чем приходит.
        /// </remarks>
        public void RemeshNeighboursOf(int3 chunkCoordinate)
        {
            for (int index = 0; index < ChunkNeighbours.COUNT; index++)
            {
                int3 neighbour = chunkCoordinate + ChunkNeighbours.OffsetOf(index);
                bool hasMesh = _meshes.IsMeshed(neighbour) || _stages.IsMeshing(neighbour);

                if (hasMesh == false)
                    continue;

                _meshes.MarkOutdated(neighbour);
                _queue.Add(neighbour);
            }
        }

        public void CollectFinished()
        {
            for (int i = _runningJobs.Count - 1; i >= 0; i--)
            {
                ChunkJob job = _runningJobs[i];

                if (job.Handle.IsCompleted == false)
                    continue;

                job.Handle.Complete();
                _runningJobs.RemoveAt(i);
                _finishedJobs.Add(job);
            }
        }

        public void UploadFinished()
        {
            if (_finishedJobs.Count == 0)
                return;

            int budget = _uploadsPerFrame;
            int keptCount = 0;

            for (int read = 0; read < _finishedJobs.Count; read++)
            {
                ChunkJob job = _finishedJobs[read];
                bool isAbandoned = _stages.Of(job.Coordinate) == ChunkStage.MeshAbandoned;

                if (isAbandoned)
                {
                    Release(job);

                    continue;
                }

                if (budget == 0)
                {
                    _finishedJobs[keptCount] = job;
                    keptCount++;

                    continue;
                }

                Upload(job);
                budget--;
            }

            _finishedJobs.RemoveRange(keptCount, _finishedJobs.Count - keptCount);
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

                if (IsMeshNeeded(coordinate) == false)
                    continue;

                if (IsEmptyOfGeometry(coordinate))
                {
                    _meshes.ShowEmpty(coordinate);

                    continue;
                }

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

        public void CompleteRunningJobs()
        {
            for (int i = 0; i < _runningJobs.Count; i++)
                _runningJobs[i].Handle.Complete();

            _runningJobs.Clear();
        }

        private void Upload(ChunkJob job)
        {
            NativeArray<ChunkVertex> vertices = _buffers.VerticesOf(job.Buffer).AsArray();
            NativeArray<int> indices = _buffers.IndicesOf(job.Buffer).AsArray();
            NativeArray<int> waterIndices = _buffers.WaterIndicesOf(job.Buffer).AsArray();

            _meshes.Show(job.Coordinate, vertices, indices, waterIndices);
            Release(job);
        }

        private void Release(ChunkJob job)
        {
            _buffers.Return(job.Buffer);
            _stages.MarkIdle(job.Coordinate);
        }

        private bool IsMeshNeeded(int3 chunkCoordinate)
        {
            if (_policy.TryGet(chunkCoordinate, out ChunkRequest request) == false || request.NeedsMesh == false)
                return false;

            return _meshes.IsUpToDate(chunkCoordinate) == false;
        }

        /// <remarks>
        /// Сплошной воздух не даёт ни одной грани, и задание на него — тридцать тысяч запросов
        /// вокселя впустую. Сплошной камень так отсеивать <b>нельзя</b>: его верхние грани
        /// видны, когда сосед сверху — воздух.
        /// </remarks>
        private bool IsEmptyOfGeometry(int3 chunkCoordinate)
        {
            return _store.TryGetUniformType(chunkCoordinate, out BlockType uniformType)
                && uniformType == BlockType.Air;
        }

        private bool TryStart(int3 chunkCoordinate)
        {
            if (_store.IsResident(chunkCoordinate) == false)
                return false;

            if (_stages.HasWorkOn(chunkCoordinate))
                return false;

            if (AreNeighboursResident(chunkCoordinate) == false)
                return false;

            if (_buffers.TryTake(out int buffer) == false)
                return false;

            ChunkMeshJob job = new ChunkMeshJob
            {
                ChunkCoordinate = chunkCoordinate,
                World = _store.CreateView(),
                IsOpaque = _blockProperties.IsOpaque,
                BlockColors = _blockProperties.Colors,
                Vertices = _buffers.VerticesOf(buffer),
                Indices = _buffers.IndicesOf(buffer),
                WaterIndices = _buffers.WaterIndicesOf(buffer)
            };

            _runningJobs.Add(new ChunkJob(chunkCoordinate, job.Schedule(), buffer));
            _stages.Set(chunkCoordinate, ChunkStage.Meshing);
            _meshes.ClearOutdated(chunkCoordinate);

            return true;
        }

        /// <remarks>
        /// Ждать надо всех двадцать шесть соседей, а не шесть граневых: затенение углов у блока
        /// в углу чанка достаёт до углового чанка, а нерезидентный чанк отвечает камнем —
        /// и на кваде остаётся лишняя тень, которая уже не сойдёт.
        ///
        /// Соседи за пределами мира по вертикали считаются готовыми: ниже мира — коренная
        /// порода, выше — воздух, и подставляет их <see cref="ChunkVoxelReader"/>.
        /// </remarks>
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
    }
}
