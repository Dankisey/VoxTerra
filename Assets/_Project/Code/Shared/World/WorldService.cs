using System;
using System.Collections.Generic;
using _Project.Code.Shared.Diagnostics;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Generation;
using _Project.Code.Shared.World.Meshing;
using _Project.Code.Shared.World.Streaming;
using Unity.Mathematics;
using Unity.Profiling;
using Zenject;

namespace _Project.Code.Shared.World
{
    /// <summary>Владелец воксельного мира: прогружает и меширует чанки вокруг центров и отдаёт симуляции чтение блоков.</summary>
    /// <remarks>
    /// Кадровый проход, а не тик симуляции: генерация и меширование — подготовка данных, их результат не привязан
    /// к тику и не переигрывается при откате предсказания.
    /// <c>Complete()</c> на бегущем задании блокирует главный поток, поэтому зовётся только после <c>IsCompleted</c>.
    /// Хранилище меняется только без бегущих заданий меширования и графа: они держат те же нативные контейнеры,
    /// и освобождение слота под заданием роняет процесс в нативном коде без стектрейса C#.
    /// </remarks>
    public sealed class WorldService : IWorld, ITickable, IDisposable
    {
        /// <remarks>
        /// Задание, поставленное в этом кадре, обычно собирается в следующем: без запаса конвейер простаивал бы
        /// через кадр. Число буферов — предел одновременно бегущих заданий.
        /// </remarks>
        private const int BUFFERS_PER_JOB_BUDGET = 2;

        private static readonly ProfilerMarker TickMarker = new ProfilerMarker("WorldService.Tick");

        private readonly ChunkStore _store;
        private readonly WorldSeed _seed;
        private readonly int _undergroundMeshRadius;
        private readonly ChunkResidencyPolicy _policy = new ChunkResidencyPolicy();
        private readonly SmoothedDuration _tickDuration = new SmoothedDuration();
        private readonly ChunkStages _stages = new ChunkStages();
        private readonly ResidencyCenterTracker _centers;
        private readonly ChunkMeshRegistry _meshes;
        private readonly GenerationBufferPool _generationBuffers;
        private readonly MeshBufferPool _meshBuffers;
        private readonly ChunkMeshingPipeline _meshing;
        private readonly ChunkGenerationPipeline _generation;
        private readonly ChunkPathGraphPipeline _pathGraph;
        private readonly DistantChunkUnloader _unloader;

        public WorldService(
            ChunkStore store,
            IChunkGenerator generator,
            BlockPropertyTables blockProperties,
            IChunkMeshSink meshSink,
            List<IChunkResidencySource> residencySources,
            WorldSeed seed,
            WorldSettings settings,
            PathGraph pathGraph
        )
        {
            _store = store;
            _seed = seed;
            _undergroundMeshRadius = settings.UndergroundMeshRadiusChunks;

            _centers = new ResidencyCenterTracker(residencySources);
            _meshes = new ChunkMeshRegistry(meshSink);
            _generationBuffers = new GenerationBufferPool(settings.GenerationJobsPerFrame * BUFFERS_PER_JOB_BUDGET);
            _meshBuffers = new MeshBufferPool(settings.MeshJobsPerFrame * BUFFERS_PER_JOB_BUDGET);

            _meshing = new ChunkMeshingPipeline(
                store,
                blockProperties,
                _policy,
                _stages,
                _meshes,
                _meshBuffers,
                settings.MeshJobsPerFrame,
                settings.MeshUploadsPerFrame
            );

            _generation = new ChunkGenerationPipeline(
                store,
                generator,
                seed,
                _policy,
                _stages,
                _meshing,
                _generationBuffers,
                settings.GenerationJobsPerFrame
            );

            _pathGraph = new ChunkPathGraphPipeline(
                store,
                blockProperties,
                _policy,
                pathGraph,
                settings.PathGraphJobsPerFrame,
                settings.PathGraphJobsPerFrame * BUFFERS_PER_JOB_BUDGET
            );

            _unloader = new DistantChunkUnloader(store, _stages, _meshes, _pathGraph, _centers, settings.UnloadHysteresisChunks);
        }

        public int ResidentChunkCount => _store.ResidentChunkCount;

        public int MeshedChunkCount => _meshes.MeshedCount;

        public double TickMilliseconds => _tickDuration.Milliseconds;

        /// <summary>Ненулевое значение — конвейер догоняет игрока.</summary>
        public int GenerationJobCount => _generation.RunningJobCount;

        public int MeshJobCount => _meshing.RunningJobCount;

        public void Tick()
        {
            // До сида генерировать нечего: мир от чужого числа разойдётся с серверным, а ландшафт по сети не едет.
            if (_seed.IsAssigned == false)
                return;

            _tickDuration.Begin();

            using (TickMarker.Auto())
                RunPipeline();

            _tickDuration.End();
        }

        public BlockType GetBlock(int3 worldPosition)
        {
            return _store.GetBlock(worldPosition);
        }

        public bool IsSolid(int3 worldPosition)
        {
            return BlockProperties.IsSolid[(int)_store.GetBlock(worldPosition)];
        }

        public bool IsResident(int3 chunkCoordinate)
        {
            return _store.IsResident(chunkCoordinate);
        }

        public void Dispose()
        {
            _generation.CompleteRunningJobs();
            _meshing.CompleteRunningJobs();
            _pathGraph.Dispose();

            _generationBuffers.Dispose();
            _meshBuffers.Dispose();
        }

        private void RunPipeline()
        {
            _centers.Collect();

            if (_centers.HaveMoved())
                RebuildResidency();

            _generation.CollectFinished();
            _meshing.CollectFinished();
            _pathGraph.CollectFinished();

            bool isStoreSafeToChange = _meshing.RunningJobCount == 0 && _pathGraph.RunningJobCount == 0;

            if (isStoreSafeToChange)
            {
                _generation.StoreFinished();
                _unloader.UnloadIfRequested();
            }

            _meshing.UploadFinished();
            _generation.ScheduleQueued();
            _meshing.ScheduleQueued();
            _pathGraph.ScheduleQueued();
        }

        private void RebuildResidency()
        {
            _centers.RememberCurrent();
            _policy.Rebuild(_centers.Current, _undergroundMeshRadius, _seed.Value, _seed.Terrain);

            _stages.AbandonUnwanted(_policy);
            _meshes.ForgetUnwanted(_policy);
            _generation.RefillQueue(_policy.Requests);
            _meshing.RefillQueue(_policy.Requests);
            _pathGraph.RefillQueue(_policy.Requests);

            _unloader.Request();
        }
    }
}
