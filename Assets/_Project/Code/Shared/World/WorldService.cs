using System;
using System.Collections.Generic;
using _Project.Code.Shared.Diagnostics;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Generation;
using _Project.Code.Shared.World.Meshing;
using _Project.Code.Shared.World.Streaming;
using Unity.Collections;
using Unity.Jobs;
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
    /// Сервис один на процесс. В host-билде серверная и клиентская половины видят один
    /// и тот же мир: два экземпляра — это удвоенная память, удвоенная генерация
    /// и возможность расхождения «мира сервера» и «мира клиента».
    /// </remarks>
    public sealed class WorldService : IWorld, ITickable, IDisposable
    {
        /// <summary>Начальная ёмкость буферов геометрии: примерный размер меша чанка со сложным рельефом.</summary>
        private const int VERTEX_BUFFER_CAPACITY = 16384;

        /// <summary>
        /// Во сколько раз буферов больше, чем заданий за кадр. Задание, поставленное в этом
        /// кадре, обычно собирается в следующем, и без запаса конвейер простаивал бы через кадр.
        /// Буферов ровно столько — это и есть предел числа одновременно бегущих заданий.
        /// </summary>
        private const int BUFFERS_PER_JOB_BUDGET = 2;

        private static readonly ProfilerMarker TickMarker = new ProfilerMarker("WorldService.Tick");

        private readonly ChunkStore _store;
        private readonly IChunkGenerator _generator;
        private readonly BlockPropertyTables _blockProperties;
        private readonly IChunkMeshSink _meshSink;
        private readonly IReadOnlyList<IChunkResidencySource> _residencySources;
        private readonly WorldSeed _seed;

        private readonly int _undergroundMeshRadius;
        private readonly int _unloadHysteresis;
        private readonly int _generationJobsPerFrame;
        private readonly int _meshJobsPerFrame;
        private readonly int _meshUploadsPerFrame;

        private readonly ChunkResidencyPolicy _policy = new ChunkResidencyPolicy();
        private readonly SmoothedDuration _tickDuration = new SmoothedDuration();

        private readonly List<float3> _centerPositions = new List<float3>();
        private readonly List<ResidencyCenter> _centers = new List<ResidencyCenter>();
        private readonly List<ResidencyCenter> _previousCenters = new List<ResidencyCenter>();

        private readonly Dictionary<int3, ChunkStage> _stageByChunk = new Dictionary<int3, ChunkStage>();
        private readonly HashSet<int3> _meshedChunks = new HashSet<int3>();
        private readonly HashSet<int3> _outdatedMeshes = new HashSet<int3>();

        private readonly List<int3> _pendingGeneration = new List<int3>();
        private readonly List<int3> _pendingMesh = new List<int3>();
        private readonly List<int3> _residentChunks = new List<int3>();
        private readonly List<int3> _coordinateBuffer = new List<int3>();

        private readonly List<GenerationTask> _generationTasks = new List<GenerationTask>();
        private readonly List<GenerationTask> _generatedResults = new List<GenerationTask>();
        private readonly List<MeshTask> _meshTasks = new List<MeshTask>();
        private readonly List<MeshTask> _meshResults = new List<MeshTask>();

        private readonly NativeArray<byte>[] _generationBuffers;
        private readonly Stack<int> _freeGenerationBuffers = new Stack<int>();
        private readonly NativeList<ChunkVertex>[] _vertexBuffers;
        private readonly NativeList<int>[] _indexBuffers;
        private readonly NativeList<int>[] _waterIndexBuffers;
        private readonly Stack<int> _freeMeshBuffers = new Stack<int>();

        private bool _isUnloadRequested;

        public WorldService(
            ChunkStore store,
            IChunkGenerator generator,
            BlockPropertyTables blockProperties,
            IChunkMeshSink meshSink,
            List<IChunkResidencySource> residencySources,
            WorldSeed seed,
            WorldSettings settings)
        {
            _store = store;
            _generator = generator;
            _blockProperties = blockProperties;
            _meshSink = meshSink;
            _residencySources = residencySources;
            _seed = seed;

            _undergroundMeshRadius = settings.UndergroundMeshRadiusChunks;
            _unloadHysteresis = settings.UnloadHysteresisChunks;
            _generationJobsPerFrame = settings.GenerationJobsPerFrame;
            _meshJobsPerFrame = settings.MeshJobsPerFrame;
            _meshUploadsPerFrame = settings.MeshUploadsPerFrame;

            _generationBuffers = new NativeArray<byte>[_generationJobsPerFrame * BUFFERS_PER_JOB_BUDGET];
            _vertexBuffers = new NativeList<ChunkVertex>[_meshJobsPerFrame * BUFFERS_PER_JOB_BUDGET];
            _indexBuffers = new NativeList<int>[_vertexBuffers.Length];
            _waterIndexBuffers = new NativeList<int>[_vertexBuffers.Length];

            AllocateBuffers();
        }

        /// <summary>Сколько чанков сейчас лежит в хранилище. Нужно профилированию.</summary>
        public int ResidentChunkCount => _store.ResidentChunkCount;

        /// <summary>Сколько чанков сейчас имеет актуальный меш. Ключевое число для решения о greedy meshing.</summary>
        public int MeshedChunkCount => _meshedChunks.Count;

        /// <summary>Сколько миллисекунд занимает кадровый проход конвейера чанков.</summary>
        public double TickMilliseconds => _tickDuration.Milliseconds;

        /// <summary>Сколько заданий генерации сейчас бежит. Ненулевое значение означает, что конвейер догоняет игрока.</summary>
        public int GenerationJobCount => _generationTasks.Count;

        /// <summary>Сколько заданий меширования сейчас бежит.</summary>
        public int MeshJobCount => _meshTasks.Count;

        public void Tick()
        {
            // До сида генерировать нечего: мир, построенный от чужого числа, разойдётся
            // с серверным, а по сети ландшафт не едет и починить расхождение будет нечем.
            if (_seed.IsAssigned == false)
                return;

            _tickDuration.Begin();

            using (TickMarker.Auto())
            {
                CollectCenters();

                if (HasCentersMoved())
                    Rebuild();

                CollectFinishedGeneration();
                CollectFinishedMeshing();

                // Хранилище меняется только когда по нему не бежит ни одного мешера.
                if (_meshTasks.Count == 0)
                {
                    StoreGeneratedResults();
                    UnloadDistantChunks();
                }

                UploadFinishedMeshes();
                ScheduleGeneration();
                ScheduleMeshing();
            }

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
            for (int i = 0; i < _generationTasks.Count; i++)
                _generationTasks[i].Handle.Complete();

            for (int i = 0; i < _meshTasks.Count; i++)
                _meshTasks[i].Handle.Complete();

            _generationTasks.Clear();
            _meshTasks.Clear();

            for (int i = 0; i < _generationBuffers.Length; i++)
            {
                if (_generationBuffers[i].IsCreated)
                    _generationBuffers[i].Dispose();
            }

            for (int i = 0; i < _vertexBuffers.Length; i++)
            {
                if (_vertexBuffers[i].IsCreated)
                    _vertexBuffers[i].Dispose();

                if (_indexBuffers[i].IsCreated)
                    _indexBuffers[i].Dispose();

                if (_waterIndexBuffers[i].IsCreated)
                    _waterIndexBuffers[i].Dispose();
            }
        }

        private static bool IsSameCenter(ResidencyCenter first, ResidencyCenter second)
        {
            return math.all(first.ChunkCoordinate == second.ChunkCoordinate)
                && first.RadiusChunks == second.RadiusChunks
                && first.RequiresMesh == second.RequiresMesh;
        }

        /// <remarks>
        /// Буферы живут дольше одного кадра, поэтому только <c>Allocator.Persistent</c>.
        /// <c>Allocator.TempJob</c> рассчитан на четыре кадра и начнёт писать предупреждения,
        /// как только бюджет заставит задание подождать своей очереди.
        /// </remarks>
        private void AllocateBuffers()
        {
            for (int i = 0; i < _generationBuffers.Length; i++)
            {
                _generationBuffers[i] = new NativeArray<byte>(WorldConstants.CHUNK_VOLUME, Allocator.Persistent);
                _freeGenerationBuffers.Push(i);
            }

            for (int i = 0; i < _vertexBuffers.Length; i++)
            {
                _vertexBuffers[i] = new NativeList<ChunkVertex>(VERTEX_BUFFER_CAPACITY, Allocator.Persistent);
                _indexBuffers[i] = new NativeList<int>(VERTEX_BUFFER_CAPACITY, Allocator.Persistent);
                _waterIndexBuffers[i] = new NativeList<int>(VERTEX_BUFFER_CAPACITY, Allocator.Persistent);
                _freeMeshBuffers.Push(i);
            }
        }

        private void CollectCenters()
        {
            _centers.Clear();

            for (int i = 0; i < _residencySources.Count; i++)
            {
                IChunkResidencySource source = _residencySources[i];

                _centerPositions.Clear();
                source.CollectCenters(_centerPositions);

                for (int position = 0; position < _centerPositions.Count; position++)
                {
                    int3 block = (int3)math.floor(_centerPositions[position]);

                    _centers.Add(new ResidencyCenter(
                        ChunkCoordinates.ToChunk(block),
                        source.RadiusChunks,
                        source.RequiresMesh));
                }
            }
        }

        /// <remarks>
        /// Полный пересчёт резидентности идёт только когда хоть один центр сменил чанк:
        /// он строит несколько тысяч записей, и делать это каждый кадр расточительно.
        /// </remarks>
        private bool HasCentersMoved()
        {
            if (_centers.Count != _previousCenters.Count)
                return true;

            for (int i = 0; i < _centers.Count; i++)
            {
                if (IsSameCenter(_centers[i], _previousCenters[i]) == false)
                    return true;
            }

            return false;
        }

        private void Rebuild()
        {
            _previousCenters.Clear();
            _previousCenters.AddRange(_centers);

            _policy.Rebuild(_centers, _undergroundMeshRadius, _seed.Value, _seed.Terrain);

            AbandonUnwantedTasks();
            HideUnwantedMeshes();
            RefillQueues();

            _isUnloadRequested = true;
        }

        /// <summary>
        /// Помечает задания по чанкам, которые больше не нужны: их результат будет выброшен,
        /// но само задание доводится до конца.
        /// </summary>
        /// <remarks>
        /// Прервать задание нельзя, а освободить буфер, по которому оно бежит, — значит
        /// уронить процесс. Поэтому отмена здесь означает только «результат не понадобится».
        /// </remarks>
        private void AbandonUnwantedTasks()
        {
            _coordinateBuffer.Clear();

            foreach (KeyValuePair<int3, ChunkStage> entry in _stageByChunk)
            {
                if (_policy.Contains(entry.Key) == false)
                    _coordinateBuffer.Add(entry.Key);
            }

            for (int i = 0; i < _coordinateBuffer.Count; i++)
            {
                int3 coordinate = _coordinateBuffer[i];

                switch (_stageByChunk[coordinate])
                {
                    case ChunkStage.Generating:
                        _stageByChunk[coordinate] = ChunkStage.GenerationAbandoned;

                        break;

                    case ChunkStage.Meshing:
                        _stageByChunk[coordinate] = ChunkStage.MeshAbandoned;

                        break;
                }
            }
        }

        private void HideUnwantedMeshes()
        {
            _coordinateBuffer.Clear();

            foreach (int3 coordinate in _meshedChunks)
            {
                if (_policy.TryGet(coordinate, out ChunkRequest request) == false || request.NeedsMesh == false)
                    _coordinateBuffer.Add(coordinate);
            }

            for (int i = 0; i < _coordinateBuffer.Count; i++)
                ForgetMesh(_coordinateBuffer[i]);
        }

        private void RefillQueues()
        {
            _pendingGeneration.Clear();
            _pendingMesh.Clear();

            IReadOnlyList<ChunkRequest> requests = _policy.Requests;

            for (int i = 0; i < requests.Count; i++)
            {
                ChunkRequest request = requests[i];

                bool isKnown = _store.IsResident(request.Coordinate) || _stageByChunk.ContainsKey(request.Coordinate);

                if (isKnown == false)
                    _pendingGeneration.Add(request.Coordinate);

                if (request.NeedsMesh && IsMeshUpToDate(request.Coordinate) == false)
                    _pendingMesh.Add(request.Coordinate);
            }
        }

        private bool IsMeshUpToDate(int3 chunkCoordinate)
        {
            return _meshedChunks.Contains(chunkCoordinate) && _outdatedMeshes.Contains(chunkCoordinate) == false;
        }

        private void CollectFinishedGeneration()
        {
            for (int i = _generationTasks.Count - 1; i >= 0; i--)
            {
                GenerationTask task = _generationTasks[i];

                if (task.Handle.IsCompleted == false)
                    continue;

                task.Handle.Complete();
                _generationTasks.RemoveAt(i);

                if (_stageByChunk[task.Coordinate] == ChunkStage.GenerationAbandoned)
                {
                    _freeGenerationBuffers.Push(task.Buffer);
                    _stageByChunk.Remove(task.Coordinate);

                    continue;
                }

                _stageByChunk[task.Coordinate] = ChunkStage.Generated;
                _generatedResults.Add(task);
            }
        }

        private void CollectFinishedMeshing()
        {
            for (int i = _meshTasks.Count - 1; i >= 0; i--)
            {
                MeshTask task = _meshTasks[i];

                if (task.Handle.IsCompleted == false)
                    continue;

                task.Handle.Complete();
                _meshTasks.RemoveAt(i);
                _meshResults.Add(task);
            }
        }

        private void StoreGeneratedResults()
        {
            for (int i = 0; i < _generatedResults.Count; i++)
            {
                GenerationTask task = _generatedResults[i];

                if (_policy.Contains(task.Coordinate))
                {
                    _store.StoreGenerated(task.Coordinate, _generationBuffers[task.Buffer]);
                    MarkNeighbourMeshesOutdated(task.Coordinate);
                }

                _freeGenerationBuffers.Push(task.Buffer);
                _stageByChunk.Remove(task.Coordinate);
            }

            _generatedResults.Clear();
        }

        /// <summary>
        /// Помечает меши всех двадцати шести соседей устаревшими: они строились, когда этого
        /// чанка ещё не было, и подставляли вместо него камень.
        /// </summary>
        /// <remarks>
        /// Соседей 26, а не 6, потому что затенение углов читает и диагональных соседей —
        /// см. <see cref="ChunkNeighbours"/>. Помечается только то, что уже замешировано
        /// или мешируется прямо сейчас, поэтому при обычной прогрузке эта пометка не даёт
        /// ни одного лишнего задания: сосед мешируется позже, чем приходит.
        /// </remarks>
        private void MarkNeighbourMeshesOutdated(int3 chunkCoordinate)
        {
            for (int index = 0; index < ChunkNeighbours.COUNT; index++)
            {
                int3 neighbour = chunkCoordinate + ChunkNeighbours.OffsetOf(index);

                if (_meshedChunks.Contains(neighbour) == false && IsMeshing(neighbour) == false)
                    continue;

                _outdatedMeshes.Add(neighbour);
                _pendingMesh.Add(neighbour);
            }
        }

        private bool IsMeshing(int3 chunkCoordinate)
        {
            return _stageByChunk.TryGetValue(chunkCoordinate, out ChunkStage stage) && stage == ChunkStage.Meshing;
        }

        private void UploadFinishedMeshes()
        {
            if (_meshResults.Count == 0)
                return;

            int budget = _meshUploadsPerFrame;
            int write = 0;

            for (int read = 0; read < _meshResults.Count; read++)
            {
                MeshTask task = _meshResults[read];

                if (_stageByChunk[task.Coordinate] == ChunkStage.MeshAbandoned)
                {
                    ReleaseMeshBuffer(task);

                    continue;
                }

                if (budget == 0)
                {
                    _meshResults[write] = task;
                    write++;

                    continue;
                }

                _meshSink.Submit(
                    task.Coordinate,
                    _vertexBuffers[task.Buffer].AsArray(),
                    _indexBuffers[task.Buffer].AsArray(),
                    _waterIndexBuffers[task.Buffer].AsArray());

                _meshedChunks.Add(task.Coordinate);
                ReleaseMeshBuffer(task);
                budget--;
            }

            _meshResults.RemoveRange(write, _meshResults.Count - write);
        }

        private void ReleaseMeshBuffer(MeshTask task)
        {
            _freeMeshBuffers.Push(task.Buffer);
            _stageByChunk.Remove(task.Coordinate);
        }

        private void ScheduleGeneration()
        {
            if (_pendingGeneration.Count == 0)
                return;

            int budget = _generationJobsPerFrame;
            int write = 0;

            for (int read = 0; read < _pendingGeneration.Count; read++)
            {
                int3 coordinate = _pendingGeneration[read];

                if (_policy.Contains(coordinate) == false)
                    continue;

                if (_store.IsResident(coordinate) || _stageByChunk.ContainsKey(coordinate))
                    continue;

                if (budget > 0 && TryStartGeneration(coordinate))
                {
                    budget--;

                    continue;
                }

                _pendingGeneration[write] = coordinate;
                write++;
            }

            _pendingGeneration.RemoveRange(write, _pendingGeneration.Count - write);
        }

        private bool TryStartGeneration(int3 chunkCoordinate)
        {
            if (_freeGenerationBuffers.Count == 0)
                return false;

            int buffer = _freeGenerationBuffers.Pop();
            JobHandle handle = _generator.Schedule(
                chunkCoordinate,
                _seed.Value,
                _seed.Terrain,
                _generationBuffers[buffer],
                default(JobHandle));

            _generationTasks.Add(new GenerationTask(chunkCoordinate, handle, buffer));
            _stageByChunk[chunkCoordinate] = ChunkStage.Generating;

            return true;
        }

        private void ScheduleMeshing()
        {
            if (_pendingMesh.Count == 0)
                return;

            int budget = _meshJobsPerFrame;
            int write = 0;

            for (int read = 0; read < _pendingMesh.Count; read++)
            {
                int3 coordinate = _pendingMesh[read];

                if (IsMeshNeeded(coordinate) == false)
                    continue;

                if (IsEmptyOfGeometry(coordinate))
                {
                    MarkMeshedWithoutGeometry(coordinate);

                    continue;
                }

                if (budget > 0 && TryStartMeshing(coordinate))
                {
                    budget--;

                    continue;
                }

                _pendingMesh[write] = coordinate;
                write++;
            }

            _pendingMesh.RemoveRange(write, _pendingMesh.Count - write);
        }

        private bool IsMeshNeeded(int3 chunkCoordinate)
        {
            if (_policy.TryGet(chunkCoordinate, out ChunkRequest request) == false || request.NeedsMesh == false)
                return false;

            return IsMeshUpToDate(chunkCoordinate) == false;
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

        private void MarkMeshedWithoutGeometry(int3 chunkCoordinate)
        {
            _meshSink.Hide(chunkCoordinate);
            _meshedChunks.Add(chunkCoordinate);
            _outdatedMeshes.Remove(chunkCoordinate);
        }

        private bool TryStartMeshing(int3 chunkCoordinate)
        {
            if (_store.IsResident(chunkCoordinate) == false)
                return false;

            if (_stageByChunk.ContainsKey(chunkCoordinate))
                return false;

            if (AreNeighboursResident(chunkCoordinate) == false)
                return false;

            if (_freeMeshBuffers.Count == 0)
                return false;

            int buffer = _freeMeshBuffers.Pop();

            _vertexBuffers[buffer].Clear();
            _indexBuffers[buffer].Clear();
            _waterIndexBuffers[buffer].Clear();

            ChunkMeshJob job = new ChunkMeshJob
            {
                ChunkCoordinate = chunkCoordinate,
                World = _store.CreateView(),
                IsOpaque = _blockProperties.IsOpaque,
                BlockColors = _blockProperties.Colors,
                Vertices = _vertexBuffers[buffer],
                Indices = _indexBuffers[buffer],
                WaterIndices = _waterIndexBuffers[buffer]
            };

            _meshTasks.Add(new MeshTask(chunkCoordinate, job.Schedule(), buffer));
            _stageByChunk[chunkCoordinate] = ChunkStage.Meshing;
            _outdatedMeshes.Remove(chunkCoordinate);

            return true;
        }

        /// <summary>
        /// Готовы ли все двадцать шесть соседей чанка.
        /// </summary>
        /// <remarks>
        /// Ждать надо именно всех, а не шесть граневых. Затенение углов читает соседа за
        /// гранью, соседа вбок и соседа по диагонали, то есть у блока в углу чанка достаёт
        /// до углового чанка. Нерезидентный чанк отвечает камнем, поэтому пропущенный
        /// диагональный сосед оставляет на кваде лишнюю тень, которая уже не сойдёт.
        /// Симптом характерный: затенённый блок на поверхности воды и такой же на дне
        /// ровно под ним — это один и тот же угол колонны чанков.
        ///
        /// Соседи за пределами мира по вертикали считаются готовыми: ниже мира — коренная
        /// порода, выше — воздух, и подставляет их <see cref="ChunkVoxelReader"/>.
        /// </remarks>
        private bool AreNeighboursResident(int3 chunkCoordinate)
        {
            for (int index = 0; index < ChunkNeighbours.COUNT; index++)
            {
                int3 neighbour = chunkCoordinate + ChunkNeighbours.OffsetOf(index);

                if (neighbour.y < 0 || neighbour.y >= WorldConstants.WORLD_HEIGHT_CHUNKS)
                    continue;

                if (_store.IsResident(neighbour) == false)
                    return false;
            }

            return true;
        }

        private void UnloadDistantChunks()
        {
            if (_isUnloadRequested == false)
                return;

            _isUnloadRequested = false;
            _store.CopyResidentCoordinates(_residentChunks);

            for (int i = 0; i < _residentChunks.Count; i++)
            {
                int3 coordinate = _residentChunks[i];

                if (IsInsideUnloadRadius(coordinate))
                    continue;

                // По чанку идёт работа: вернёмся к нему, когда она закончится.
                if (_stageByChunk.ContainsKey(coordinate))
                {
                    _isUnloadRequested = true;

                    continue;
                }

                _store.Release(coordinate);
                ForgetMesh(coordinate);
            }
        }

        /// <remarks>
        /// Радиус выгрузки строго больше радиуса самого центра — на величину гистерезиса.
        /// Без этого зазора чанк на границе грузился бы и выгружался на каждом шаге игрока
        /// туда-сюда, и профилировщик показывал бы постоянную работу заданий при неподвижной
        /// картинке.
        /// </remarks>
        private bool IsInsideUnloadRadius(int3 chunkCoordinate)
        {
            for (int i = 0; i < _centers.Count; i++)
            {
                ResidencyCenter center = _centers[i];
                int limit = center.RadiusChunks + _unloadHysteresis;
                int distance = math.max(
                    math.abs(chunkCoordinate.x - center.ChunkCoordinate.x),
                    math.abs(chunkCoordinate.z - center.ChunkCoordinate.z));

                if (distance <= limit)
                    return true;
            }

            return false;
        }

        private void ForgetMesh(int3 chunkCoordinate)
        {
            _outdatedMeshes.Remove(chunkCoordinate);

            if (_meshedChunks.Remove(chunkCoordinate))
                _meshSink.Hide(chunkCoordinate);
        }

        private readonly struct GenerationTask
        {
            public readonly int3 Coordinate;
            public readonly JobHandle Handle;
            public readonly int Buffer;

            public GenerationTask(int3 coordinate, JobHandle handle, int buffer)
            {
                Coordinate = coordinate;
                Handle = handle;
                Buffer = buffer;
            }
        }

        private readonly struct MeshTask
        {
            public readonly int3 Coordinate;
            public readonly JobHandle Handle;
            public readonly int Buffer;

            public MeshTask(int3 coordinate, JobHandle handle, int buffer)
            {
                Coordinate = coordinate;
                Handle = handle;
                Buffer = buffer;
            }
        }
    }
}
