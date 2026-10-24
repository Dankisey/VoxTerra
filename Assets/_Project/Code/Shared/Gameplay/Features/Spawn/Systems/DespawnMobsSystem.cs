using System;
using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Entitas;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Spawn;

namespace _Project.Code.Shared.Gameplay.Features.Spawn.Systems
{
    public sealed class DespawnMobsSystem : IExecuteSystem
    {
        private readonly List<GameEntity> _mobBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _playerBuffer = new List<GameEntity>();
        private readonly Comparison<GameEntity> _byNetworkId = (first, second) => first.networkId.Value.CompareTo(second.networkId.Value);
        private readonly GameContext _game;
        private readonly IMobSpawnFactory _factory;
        private readonly MobSettings _settings;
        private readonly WorldSettings _worldSettings;
        private readonly IWorld _world;
        private readonly IGroup<GameEntity> _mobs;
        private readonly IGroup<GameEntity> _players;
        private readonly MobSpawnArea _mobSpawnArea;

        public DespawnMobsSystem(Contexts contexts, IMobSpawnFactory factory, MobSettings settings, WorldSettings worldSettings, IWorld world,
            MobSpawnArea mobSpawnAreaDependency
        )
        {
            _mobSpawnArea = mobSpawnAreaDependency;
            _game = contexts.game;
            _factory = factory;
            _settings = settings;
            _worldSettings = worldSettings;
            _world = world;
            _mobs = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.Position, GameMatcher.NetworkId));
            _players = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Player, GameMatcher.Position, GameMatcher.NetworkId));
        }

        public void Execute()
        {
            _mobs.GetEntities(_mobBuffer).Sort(_byNetworkId);
            _players.GetEntities(_playerBuffer).Sort(_byNetworkId);
            uint tick = (uint)_game.simulationTick.Value;
            int unloadRadius = _worldSettings.SimulationRadiusChunks + _worldSettings.UnloadHysteresisChunks;

            foreach (GameEntity mob in _mobBuffer)
            {
                bool hasExpiredCorpse = mob.isDead && mob.hasDeathTick && tick >= mob.deathTick.Value + (uint)_settings.CorpseTicks;
                bool isKept = _mobSpawnArea.IsWithinRadius(mob.position.Value, _playerBuffer, unloadRadius);
                int3 chunk = default(ChunkCoordinates).ToChunk((int3)math.floor(mob.position.Value));
                bool hasResidentChunk = _world.IsResident(chunk);

                if (hasExpiredCorpse || isKept == false || hasResidentChunk == false)
                    _factory.Destroy(mob);
            }
        }
    }
}
