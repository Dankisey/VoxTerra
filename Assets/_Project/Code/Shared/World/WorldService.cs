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
    /// <summary>
    /// Владелец воксельного мира: держит вокруг игроков и камеры прогруженные чанки,
    /// меширует их и отдаёт симуляции единственный способ читать блоки.
    /// </summary>
    /// <remarks>
    /// Конвейер живёт на кадровом проходе, а не в тике симуляции, и это принципиально:
    /// генерация и меширование — это подготовка данных, а не игровая логика, их результат
    /// не обязан приходить в конкретном тике и не переигрывается при откате предсказания.
    ///
    /// <b>Задание никогда не ждут.</b> <c>Complete()</c> зовётся только после того, как
    /// <c>IsCompleted</c> сказал «готово». Вызов <c>Complete()</c> на бегущем задании
    /// блокирует главный поток — это и есть источник фризов, которые потом ищут в мешере.
    ///
    /// <b>Хранилище нельзя менять, пока по нему бежит задание меширования.</b> Мешер читает
    /// весь мир через <see cref="ChunkStoreView"/>, то есть держит те же нативные контейнеры,
    /// что и хранилище. Поэтому результаты генерации ложатся в стор и чанки выгружаются
    /// только в кадре, когда ни одного задания меширования не бежит. Освобождение слота,
    /// по которому идёт задание, роняет процесс в нативном коде без стектрейса C#.
    ///
    /// <b>Чанк мешируется только когда сгенерированы все двадцать шесть его соседей</b> —
    /// граневые, рёберные и угловые. Нерезидентный сосед отвечает камнем: за гранью это
    /// даёт дыру в стене, по диагонали — лишнюю тень на кваде, и ни то ни другое само
    /// не зарастёт. Ровно поэтому пришедший чанк помечает соседей устаревшими.
    ///
    /// <b>Граф связности для путей мобов строится третьей половиной конвейера</b> — только вокруг
    /// серверных центров и тоже заданиями, которые не ждут; они читают хранилище, как мешер.
    ///
    /// Сервис один на мир. В host-билде серверная и клиентская половины видят один
    /// и тот же экземпляр мира: два экземпляра — это удвоенная память, удвоенная генерация
    /// и возможность расхождения «мира сервера» и «мира клиента».
    /// </remarks>
    public sealed class WorldService : IWorld, ITickable, IDisposable
    {
        /// <summary>
        /// Во сколько раз буферов больше, чем заданий за кадр. Задание, поставленное в этом
        /// кадре, обычно собирается в следующем, и без запаса конвейер простаивал бы через кадр.
        /// Буферов ровно столько — это и есть предел числа одновременно бегущих заданий.
        /// </summary>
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

        /// <summary>Сколько чанков сейчас лежит в хранилище. Нужно профилированию.</summary>
        public int ResidentChunkCount => _store.ResidentChunkCount;

        /// <summary>Сколько чанков сейчас имеет актуальный меш. Ключевое число для решения о greedy meshing.</summary>
        public int MeshedChunkCount => _meshes.MeshedCount;

        /// <summary>Сколько миллисекунд занимает кадровый проход конвейера чанков.</summary>
        public double TickMilliseconds => _tickDuration.Milliseconds;

        /// <summary>Сколько заданий генерации сейчас бежит. Ненулевое значение означает, что конвейер догоняет игрока.</summary>
        public int GenerationJobCount => _generation.RunningJobCount;

        /// <summary>Сколько заданий меширования сейчас бежит.</summary>
        public int MeshJobCount => _meshing.RunningJobCount;

        public void Tick()
        {
            // До сида генерировать нечего: мир, построенный от чужого числа, разойдётся
            // с серверным, а по сети ландшафт не едет и починить расхождение будет нечем.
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
