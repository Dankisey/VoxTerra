using System.Collections.Generic;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Generation;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{
    /// <summary>
    /// Половина конвейера, которая генерирует недостающие чанки и кладёт результат в хранилище.
    /// </summary>
    /// <remarks>
    /// <b>Задание никогда не ждут.</b> <c>Complete()</c> зовётся только после того, как
    /// <c>IsCompleted</c> сказал «готово»: вызов на бегущем задании блокирует главный поток.
    ///
    /// Готовый результат лежит в буфере до <see cref="StoreFinished"/>, а когда его звать,
    /// решает владелец конвейера: хранилище правится только пока не бежит ни одного мешера.
    /// </remarks>
    public sealed class ChunkGenerationPipeline
    {
        private readonly ChunkStore _store;
        private readonly IChunkGenerator _generator;
        private readonly WorldSeed _seed;
        private readonly ChunkResidencyPolicy _policy;
        private readonly ChunkStages _stages;
        private readonly ChunkMeshingPipeline _meshing;
        private readonly GenerationBufferPool _buffers;
        private readonly int _jobsPerFrame;
        private readonly List<int3> _queue = new List<int3>();
        private readonly List<ChunkJob> _runningJobs = new List<ChunkJob>();
        private readonly List<ChunkJob> _finishedJobs = new List<ChunkJob>();

        public ChunkGenerationPipeline(
            ChunkStore store,
            IChunkGenerator generator,
            WorldSeed seed,
            ChunkResidencyPolicy policy,
            ChunkStages stages,
            ChunkMeshingPipeline meshing,
            GenerationBufferPool buffers,
            int jobsPerFrame
        )
        {
            _store = store;
            _generator = generator;
            _seed = seed;
            _policy = policy;
            _stages = stages;
            _meshing = meshing;
            _buffers = buffers;
            _jobsPerFrame = jobsPerFrame;
        }

        public int RunningJobCount => _runningJobs.Count;

        public void RefillQueue(IReadOnlyList<ChunkRequest> requests)
        {
            _queue.Clear();

            for (int i = 0; i < requests.Count; i++)
            {
                ChunkRequest request = requests[i];

                if (IsKnown(request.Coordinate) == false)
                    _queue.Add(request.Coordinate);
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

                bool isAbandoned = _stages.Of(job.Coordinate) == ChunkStage.GenerationAbandoned;

                if (isAbandoned)
                {
                    _buffers.Return(job.Buffer);
                    _stages.MarkIdle(job.Coordinate);

                    continue;
                }

                _stages.Set(job.Coordinate, ChunkStage.Generated);
                _finishedJobs.Add(job);
            }
        }

        public void StoreFinished()
        {
            for (int i = 0; i < _finishedJobs.Count; i++)
            {
                ChunkJob job = _finishedJobs[i];
                bool isStillWanted = _policy.Contains(job.Coordinate);

                if (isStillWanted)
                {
                    _store.StoreGenerated(job.Coordinate, _buffers.BlocksOf(job.Buffer));
                    _meshing.RemeshNeighboursOf(job.Coordinate);
                }

                _buffers.Return(job.Buffer);
                _stages.MarkIdle(job.Coordinate);
            }

            _finishedJobs.Clear();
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

                if (_policy.Contains(coordinate) == false)
                    continue;

                if (IsKnown(coordinate))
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

        public void CompleteRunningJobs()
        {
            for (int i = 0; i < _runningJobs.Count; i++)
                _runningJobs[i].Handle.Complete();

            _runningJobs.Clear();
        }

        /// <summary>Лежит ли чанк в хранилище или идёт ли по нему работа.</summary>
        private bool IsKnown(int3 chunkCoordinate)
        {
            return _store.IsResident(chunkCoordinate) || _stages.HasWorkOn(chunkCoordinate);
        }

        private bool TryStart(int3 chunkCoordinate)
        {
            if (_buffers.TryTake(out int buffer) == false)
                return false;

            JobHandle handle = _generator.Schedule(
                chunkCoordinate,
                _seed.Value,
                _seed.Terrain,
                _buffers.BlocksOf(buffer),
                default(JobHandle)
            );

            _runningJobs.Add(new ChunkJob(chunkCoordinate, handle, buffer));
            _stages.Set(chunkCoordinate, ChunkStage.Generating);

            return true;
        }
    }
}
