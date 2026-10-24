using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Stats;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Generation;
using _Project.Code.Tests.Infrastructure;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Movement
{
    public sealed class MovementTestWorld : IWorld, IDisposable
    {
        public const int FLAT_SURFACE_HEIGHT = 10;

        public const float GROUND_HEIGHT = FLAT_SURFACE_HEIGHT + 1;

        public const float CHARACTER_RADIUS = 0.4f;
        public const float CHARACTER_HEIGHT = 2f;

        private const int GRID_RADIUS_CHUNKS = 1;

        private const int CHUNK_LAYERS_WITH_AIR = 2;

        private const int SLOT_CAPACITY = 32;

        private readonly ChunkStore _store = new ChunkStore(SLOT_CAPACITY);
        private readonly Dictionary<int3, BlockType> _placedBlocks = new Dictionary<int3, BlockType>();
        private readonly BlockPropertyTables _blockTables;
        private readonly PathGraph _pathGraph;

        private SimulationTestHost _simulation;
        private CombatCatalog _combatCatalog;
        private uint _nextNetworkId = 1;
        private readonly BlockProperties _blockProperties;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MovementTestWorld()
        {
            _pathGraph = new PathGraph();
            _blockTables = new BlockPropertyTables(properties: _testComposition.Get<BlockProperties>());
            _blockProperties = _testComposition.Get<BlockProperties>();
            Contexts = new Contexts();
            MovementSettings = ScriptableObject.CreateInstance<MovementSettings>();
            BuildGround();
        }

        public Contexts Contexts { get; }

        public MovementSettings MovementSettings { get; }

        public GameContext Game => Contexts.game;

        public ChunkStore Store => _store;

        public BlockPropertyTables BlockTables => _blockTables;

        public PathGraph PathGraph => _pathGraph;

        public ChunkBlockReader BlockReader => new ChunkBlockReader(_store.CreateView(), _blockTables.IsSolid);

        public BlockType GetBlock(int3 worldPosition)
        {
            return _store.GetBlock(worldPosition);
        }

        public bool IsSolid(int3 worldPosition)
        {
            return _blockProperties.IsSolid[(int)_store.GetBlock(worldPosition)];
        }

        public bool IsResident(int3 chunkCoordinate)
        {
            return _store.IsResident(chunkCoordinate);
        }

        public void PlaceBlock(int3 worldPosition, BlockType blockType)
        {
            _placedBlocks[worldPosition] = blockType;
            RebuildChunk(default(ChunkCoordinates).ToChunk(worldPosition));
        }

        public void PlaceBlocksInBox(int3 from, int3 to, BlockType blockType)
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
                        touchedChunks.Add(default(ChunkCoordinates).ToChunk(position));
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
            SimulationTestHost simulation = StartedSimulation();

            for (int tick = 0; tick < ticks; tick++)
                simulation.RunTick();
        }

        public void Dispose()
        {
            _simulation?.Dispose();
            _store.Dispose();
            _blockTables.Dispose();
            _pathGraph.Dispose();
            UnityEngine.Object.DestroyImmediate(MovementSettings);

            if (_combatCatalog != null)
                UnityEngine.Object.DestroyImmediate(_combatCatalog);
        }

        private SimulationTestHost StartedSimulation()
        {
            if (_simulation != null)
                return _simulation;

            _combatCatalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _simulation = new SimulationTestHost(Contexts)
                .With<IWorld>(this)
                .With(MovementSettings)
                .With(_combatCatalog);

            _simulation.StartOnly(typeof(CharacterCapabilitiesFeature), typeof(MovementFeature));

            return _simulation;
        }

        private void BuildGround()
        {
            for (int x = -GRID_RADIUS_CHUNKS; x <= GRID_RADIUS_CHUNKS; x++)
            {
                for (int z = -GRID_RADIUS_CHUNKS; z <= GRID_RADIUS_CHUNKS; z++)
                    RebuildChunk(new int3(x, 0, z));
            }
        }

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
            int3 origin = default(ChunkCoordinates).ToWorldOrigin(chunkCoordinate);

            foreach (KeyValuePair<int3, BlockType> placed in _placedBlocks)
            {
                if (math.all(default(ChunkCoordinates).ToChunk(placed.Key) == chunkCoordinate) == false)
                    continue;

                blocks[default(PackedVoxels).IndexOf(placed.Key - origin)] = (byte)placed.Value;
            }
        }
    }
}
