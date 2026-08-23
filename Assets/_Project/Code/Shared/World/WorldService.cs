using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Generation;
using _Project.Code.Shared.World.Meshing;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using Zenject;

namespace _Project.Code.Shared.World
{
    /// <summary>
    /// Владелец воксельного мира: генерирует чанки, меширует их и отдаёт симуляции
    /// единственный способ читать блоки.
    /// </summary>
    /// <remarks>
    /// В этом плане конвейер вырожденный: фиксированная сетка чанков вокруг начала координат
    /// строится целиком на инициализации, синхронно. Пауза при старте сцены ожидаема —
    /// бюджет на кадр и асинхронный конвейер появятся в плане 04 вместе со стримингом.
    ///
    /// Порядок «сначала все данные, потом все меши» обязателен и переставлять его нельзя:
    /// мешер читает соседние чанки, а нерезидентный сосед отвечает камнем, и чанк,
    /// замешированный до соседа, получит дыру в стене, которая сама не зарастёт.
    ///
    /// Сервис один на процесс. В host-билде серверная и клиентская половины видят один
    /// и тот же мир: два экземпляра — это удвоенная память, удвоенная генерация
    /// и возможность расхождения «мира сервера» и «мира клиента».
    /// </remarks>
    public sealed class WorldService : IWorld, IInitializable
    {
        /// <summary>Начальная ёмкость буферов геометрии: примерный размер меша чанка со сложным рельефом.</summary>
        private const int VERTEX_BUFFER_CAPACITY = 16384;

        private readonly ChunkStore _store;
        private readonly IChunkGenerator _generator;
        private readonly BlockPropertyTables _blockProperties;
        private readonly IChunkMeshSink _meshSink;
        private readonly int _gridRadius;

        public WorldService(
            ChunkStore store,
            IChunkGenerator generator,
            BlockPropertyTables blockProperties,
            IChunkMeshSink meshSink,
            WorldSettings settings)
        {
            _store = store;
            _generator = generator;
            _blockProperties = blockProperties;
            _meshSink = meshSink;
            _gridRadius = settings.GridRadiusChunks;
        }

        public void Initialize()
        {
            GenerateGrid();
            MeshGrid();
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

        private void GenerateGrid()
        {
            NativeArray<byte> blocks = new NativeArray<byte>(WorldConstants.CHUNK_VOLUME, Allocator.Persistent);

            try
            {
                for (int x = -_gridRadius; x <= _gridRadius; x++)
                {
                    for (int z = -_gridRadius; z <= _gridRadius; z++)
                    {
                        for (int y = 0; y < WorldConstants.WORLD_HEIGHT_CHUNKS; y++)
                            GenerateChunk(new int3(x, y, z), blocks);
                    }
                }
            }
            finally
            {
                blocks.Dispose();
            }
        }

        private void GenerateChunk(int3 chunkCoordinate, NativeArray<byte> blocks)
        {
            JobHandle handle = _generator.Schedule(chunkCoordinate, blocks, default(JobHandle));
            handle.Complete();

            _store.StoreGenerated(chunkCoordinate, blocks);
        }

        private void MeshGrid()
        {
            NativeList<ChunkVertex> vertices = new NativeList<ChunkVertex>(VERTEX_BUFFER_CAPACITY, Allocator.Persistent);
            NativeList<int> indices = new NativeList<int>(VERTEX_BUFFER_CAPACITY, Allocator.Persistent);

            try
            {
                for (int x = -_gridRadius; x <= _gridRadius; x++)
                {
                    for (int z = -_gridRadius; z <= _gridRadius; z++)
                    {
                        for (int y = 0; y < WorldConstants.WORLD_HEIGHT_CHUNKS; y++)
                            MeshChunk(new int3(x, y, z), vertices, indices);
                    }
                }
            }
            finally
            {
                vertices.Dispose();
                indices.Dispose();
            }
        }

        private void MeshChunk(int3 chunkCoordinate, NativeList<ChunkVertex> vertices, NativeList<int> indices)
        {
            // Сплошной воздух не даёт ни одной грани. Сплошной камень так отсеивать нельзя:
            // его верхние грани видны, когда сосед сверху — воздух.
            if (_store.TryGetUniformType(chunkCoordinate, out BlockType uniformType) && uniformType == BlockType.Air)
                return;

            vertices.Clear();
            indices.Clear();

            ChunkMeshJob job = new ChunkMeshJob
            {
                ChunkCoordinate = chunkCoordinate,
                World = _store.CreateView(),
                IsOpaque = _blockProperties.IsOpaque,
                BlockColors = _blockProperties.Colors,
                Vertices = vertices,
                Indices = indices
            };

            job.Schedule().Complete();

            _meshSink.Submit(chunkCoordinate, vertices.AsArray(), indices.AsArray());
        }
    }
}
