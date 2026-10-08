using System;
using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Stats;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Generation;
using Entitas;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Movement
{
    /// <summary>
    /// Минимальная симуляция движения для тестов: воксельный мир, контекст,
    /// конвейер систем и один тик.
    /// </summary>
    /// <remarks>
    /// Ни сцены, ни игрока, ни Unity-объектов здесь нет, и это главная выгода от того,
    /// что вся логика живёт в системах: тест создаёт контекст, кладёт данные, прогоняет
    /// тики и смотрит на числа. Такой тест идёт доли секунды и остаётся единственной
    /// реальной страховкой от расхождений, когда в вехе M5 клиент начнёт переигрывать тики.
    ///
    /// Мир — настоящий: то же хранилище чанков и тот же генератор, что и в игре, только
    /// генератор плоский. Пол на фиксированной высоте нужен потому, что нулевой высоты
    /// у воксельного мира нет: ниже нуля мир отвечает камнем, и «пол на y = 0» означал бы
    /// персонажа, замурованного в камне.
    ///
    /// Порядок систем повторяет MovementFeature. Меняешь порядок там — меняй и здесь,
    /// иначе тесты перестанут проверять то, что реально выполняется в игре.
    /// </remarks>
    public sealed class MovementTestWorld : IWorld, IDisposable
    {
        /// <summary>Высота верхнего блока пола.</summary>
        public const int FLAT_SURFACE_HEIGHT = 10;

        /// <summary>Высота, на которой стоят ступни персонажа: верхняя грань блока пола.</summary>
        public const float GROUND_HEIGHT = FLAT_SURFACE_HEIGHT + 1;

        public const float CHARACTER_RADIUS = 0.4f;
        public const float CHARACTER_HEIGHT = 2f;

        /// <summary>Радиус сетки чанков вокруг начала координат. Больше тестам не нужно.</summary>
        private const int GRID_RADIUS_CHUNKS = 1;

        /// <summary>Слоёв чанков по вертикали вместе с необязательным слоем воздуха.</summary>
        private const int CHUNK_LAYERS_WITH_AIR = 2;

        /// <summary>Слотов чанков с запасом: тестовая сетка занимает девять.</summary>
        private const int SLOT_CAPACITY = 32;

        private readonly ChunkStore _store = new ChunkStore(SLOT_CAPACITY);
        private readonly Dictionary<int3, BlockType> _placedBlocks = new Dictionary<int3, BlockType>();
        private readonly BlockPropertyTables _blockTables = new BlockPropertyTables();
        private readonly PathGraph _pathGraph = new PathGraph();
        private readonly Systems _systems;

        private uint _nextNetworkId = 1;

        public MovementTestWorld()
        {
            Contexts = new Contexts();
            MovementSettings = ScriptableObject.CreateInstance<MovementSettings>();
            BuildGround();

            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(Contexts));
            _systems.Add(new ApplyInputToMovementSystem(Contexts));
            _systems.Add(new ApplyMobClimbSystem(Contexts, this, MovementSettings));
            _systems.Add(new ApplyMoveDirectionSystem(Contexts));
            _systems.Add(new ApplyJumpSystem(Contexts));
            _systems.Add(new ApplyGravitySystem(Contexts, this, MovementSettings));
            _systems.Add(new MoveWithVoxelCollisionSystem(Contexts, this, MovementSettings));
            _systems.Add(new ResolveCapsuleOverlapsSystem(Contexts, this, MovementSettings));
            _systems.Add(new SeparatePersonalSpacesSystem(Contexts, this, MovementSettings));
            _systems.Add(new MarkGroundedSystem(Contexts, this));
            _systems.Add(new MarkSwimmingSystem(Contexts, this, MovementSettings));
            _systems.Add(new DecayPendingImpulsesSystem(Contexts, MovementSettings));
            _systems.Add(new RotateTowardsMoveDirectionSystem(Contexts, MovementSettings));
            _systems.Initialize();
        }

        public Contexts Contexts { get; }

        /// <summary>
        /// Настройки движения со значениями по умолчанию из самого класса.
        /// </summary>
        /// <remarks>
        /// Создаются через <c>CreateInstance</c>, а не читаются из ассета: тест обязан
        /// проверять арифметику систем, а не содержимое файла в <c>Settings/</c>. Иначе
        /// правка гравитации в инспекторе красила бы тесты падения.
        /// </remarks>
        public MovementSettings MovementSettings { get; }

        public GameContext Game => Contexts.game;

        public ChunkStore Store => _store;

        public BlockPropertyTables BlockTables => _blockTables;

        /// <summary>Граф связности тестового мира; пуст, пока не позван <see cref="BuildPathGraph"/>.</summary>
        public PathGraph PathGraph => _pathGraph;

        /// <summary>Чтение блоков для заданий Burst; берётся заново после каждой правки мира.</summary>
        public ChunkBlockReader BlockReader => new ChunkBlockReader(_store.CreateView(), _blockTables.IsSolid);

        /// <summary>Точка на полу: ступни персонажа, стоящего на блоке пола.</summary>
        public static float3 GroundPosition(float x, float z)
        {
            return new float3(x, GROUND_HEIGHT, z);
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

        /// <summary>Ставит блок поверх плоского пола и перестраивает его чанк.</summary>
        /// <remarks>
        /// Правки блока в хранилище пока нет — она появится вехой M11 вместе с дельтами.
        /// До тех пор чанк проще пересобрать целиком: тестам это ничего не стоит.
        /// </remarks>
        public void PlaceBlock(int3 worldPosition, BlockType blockType)
        {
            _placedBlocks[worldPosition] = blockType;
            RebuildChunk(ChunkCoordinates.ToChunk(worldPosition));
        }

        /// <summary>Заполняет блоками прямоугольный объём — стену, столб или ступеньку теста.</summary>
        /// <remarks>
        /// Затронутые чанки пересобираются по одному разу, а не на каждый блок: пересборка
        /// чанка стоит целой генерации, и стена из двадцати блоков заметно тормозила бы тест.
        /// </remarks>
        public void PlaceWall(int3 from, int3 to, BlockType blockType)
        {
            HashSet<int3> touchedChunks = new HashSet<int3>();

            for (int y = from.y; y <= to.y; y++)
            {
                for (int z = from.z; z <= to.z; z++)
                {
                    for (int x = from.x; x <= to.x; x++)
                    {
                        int3 position = new int3(x, y, z);

                        _placedBlocks[position] = blockType;
                        touchedChunks.Add(ChunkCoordinates.ToChunk(position));
                    }
                }
            }

            foreach (int3 chunkCoordinate in touchedChunks)
                RebuildChunk(chunkCoordinate);
        }

        public GameEntity CreateCharacter(float3 position, float speed, float jumpSpeed, bool isGrounded)
        {
            GameEntity entity = Game.CreateEntity();

            entity.AddNetworkId(_nextNetworkId);
            _nextNetworkId++;

            entity.AddPosition(position);
            entity.AddRotation(quaternion.identity);
            entity.AddVelocity(float3.zero);
            entity.AddDirection(float3.zero);
            entity.AddMoveSpeed(speed);
            entity.AddJumpSpeed(jumpSpeed);
            entity.AddCapsuleShape(CHARACTER_RADIUS, CHARACTER_HEIGHT);
            entity.AddInput(default(InputCommand));
            entity.isGrounded = isGrounded;

            return entity;
        }

        public void SetInput(GameEntity entity, float2 moveAxis, bool isJumpRequested, float yaw = 0f)
        {
            entity.ReplaceInput(new InputCommand(0, moveAxis, yaw, 0f, isJumpRequested));
        }

        /// <summary>Строит граф связности всех прогруженных чанков тестовой сетки сразу, после правок мира.</summary>
        /// <remarks>Без <see cref="AddAirLayerAbove"/> сетка — один слой чанков; выше и за краем мир отвечает камнем, как у края прогрузки.</remarks>
        public void BuildPathGraph()
        {
            using (PathGraphBuildSlot slot = new PathGraphBuildSlot())
            {
                for (int y = 0; y < CHUNK_LAYERS_WITH_AIR; y++)
                {
                    for (int x = -GRID_RADIUS_CHUNKS; x <= GRID_RADIUS_CHUNKS; x++)
                    {
                        for (int z = -GRID_RADIUS_CHUNKS; z <= GRID_RADIUS_CHUNKS; z++)
                        {
                            int3 chunk = new int3(x, y, z);

                            if (_store.IsResident(chunk) == false)
                                continue;

                            slot.CreateJob(BlockReader, chunk).Run();
                            slot.ApplyTo(_pathGraph, chunk);
                        }
                    }
                }
            }
        }

        /// <summary>Прогружает над сеткой слой чанков из сплошного воздуха — для проверок высоко над землёй.</summary>
        /// <remarks>
        /// По умолчанию его нет: выше слоя мир отвечает камнем, и старые тесты движения на это опираются.
        /// Плоский генератор выше поверхности даёт однородный воздух, и хранилище кладёт его без слота.
        /// </remarks>
        public void AddAirLayerAbove()
        {
            for (int x = -GRID_RADIUS_CHUNKS; x <= GRID_RADIUS_CHUNKS; x++)
            {
                for (int z = -GRID_RADIUS_CHUNKS; z <= GRID_RADIUS_CHUNKS; z++)
                    RebuildChunk(new int3(x, 1, z));
            }
        }

        public void RunTicks(int ticks)
        {
            for (int tick = 0; tick < ticks; tick++)
            {
                _systems.Execute();
                _systems.Cleanup();
            }
        }

        public void Dispose()
        {
            _store.Dispose();
            _blockTables.Dispose();
            _pathGraph.Dispose();
            UnityEngine.Object.DestroyImmediate(MovementSettings);
        }

        private void BuildGround()
        {
            for (int x = -GRID_RADIUS_CHUNKS; x <= GRID_RADIUS_CHUNKS; x++)
            {
                for (int z = -GRID_RADIUS_CHUNKS; z <= GRID_RADIUS_CHUNKS; z++)
                    RebuildChunk(new int3(x, 0, z));
            }
        }

        /// <remarks>
        /// Задание генерации выполняется через <c>Run</c>, то есть прямо на вызывающем потоке,
        /// а не планируется. Тесту нужен результат немедленно, и планировщик заданий здесь
        /// не даёт ничего, кроме лишней зависимости от состояния редактора.
        /// </remarks>
        private void RebuildChunk(int3 chunkCoordinate)
        {
            NativeArray<byte> blocks = new NativeArray<byte>(WorldConstants.CHUNK_VOLUME, Allocator.Persistent);

            try
            {
                FlatWorldGenerationJob job = new FlatWorldGenerationJob
                {
                    ChunkCoordinate = chunkCoordinate,
                    SurfaceHeight = FLAT_SURFACE_HEIGHT,
                    Blocks = blocks
                };

                job.Run();
                ApplyPlacedBlocks(chunkCoordinate, blocks);
                _store.StoreGenerated(chunkCoordinate, blocks);
            }
            finally
            {
                blocks.Dispose();
            }
        }

        private void ApplyPlacedBlocks(int3 chunkCoordinate, NativeArray<byte> blocks)
        {
            int3 origin = ChunkCoordinates.ToWorldOrigin(chunkCoordinate);

            foreach (KeyValuePair<int3, BlockType> placed in _placedBlocks)
            {
                if (math.all(ChunkCoordinates.ToChunk(placed.Key) == chunkCoordinate) == false)
                    continue;

                blocks[PackedVoxels.IndexOf(placed.Key - origin)] = (byte)placed.Value;
            }
        }
    }
}
