using System;
using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Spawn.Systems
{
    /// <summary>Запоминает выбитые места и ведёт общий приостанавливаемый срок лагеря.</summary>
    public sealed class UpdateMobSpawnMemorySystem : IExecuteSystem
    {
        private const int PROTECTION_CHUNKS = 1;
        private readonly List<GameEntity> _deadBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _groupBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _defeatedBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _playerBuffer = new List<GameEntity>();
        private readonly Comparison<GameEntity> _byNetworkId = (first, second) => first.networkId.Value.CompareTo(second.networkId.Value);
        private readonly Comparison<GameEntity> _byGroupKey = (first, second) => first.mobSpawnGroupKey.Value.CompareTo(second.mobSpawnGroupKey.Value);
        private readonly Comparison<GameEntity> _bySpawnKey = (first, second) => first.defeatedMobSpawnKey.Value.CompareTo(second.defeatedMobSpawnKey.Value);
        private readonly GameContext _game;
        private readonly MobSettings _settings;
        private readonly IGroup<GameEntity> _dead;
        private readonly IGroup<GameEntity> _groups;
        private readonly IGroup<GameEntity> _defeated;
        private readonly IGroup<GameEntity> _players;

        public UpdateMobSpawnMemorySystem(Contexts contexts, MobSettings settings)
        {
            _game = contexts.game;
            _settings = settings;
            _dead = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.Dead, GameMatcher.MobSpawnKey, GameMatcher.MobSpawnBounds, GameMatcher.NetworkId)
                .NoneOf(GameMatcher.MobSpawnDeathRecorded));
            _groups = _game.GetGroup(GameMatcher.AllOf(GameMatcher.MobSpawnGroupKey, GameMatcher.MobSpawnBounds, GameMatcher.MobRespawnCountdown));
            _defeated = _game.GetGroup(GameMatcher.DefeatedMobSpawnKey);
            _players = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Player, GameMatcher.Position, GameMatcher.NetworkId));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            _players.GetEntities(_playerBuffer).Sort(_byNetworkId);
            _dead.GetEntities(_deadBuffer).Sort(_byNetworkId);

            foreach (GameEntity mob in _deadBuffer)
                Remember(mob, tick);

            _groups.GetEntities(_groupBuffer).Sort(_byGroupKey);

            foreach (GameEntity group in _groupBuffer)
                AdvanceCountdown(group, tick);
        }

        private void Remember(GameEntity mob, uint tick)
        {
            MobSpawnKey key = mob.mobSpawnKey.Value;
            MobSpawnKey groupKey = key.ToGroupKey();
            GameEntity group = _game.GetEntityWithMobSpawnGroupKey(groupKey);

            if (group == null)
            {
                group = _game.CreateEntity();
                group.AddMobSpawnGroupKey(groupKey);
                group.AddMobSpawnBounds(mob.mobSpawnBounds.Value);
            }

            bool isPaused = group.mobSpawnBounds.Value.IsNearPlayers(_playerBuffer, PROTECTION_CHUNKS);
            group.ReplaceMobRespawnCountdown(_settings.Spawning.RespawnTicks, tick, isPaused);

            if (_game.GetEntityWithDefeatedMobSpawnKey(key) == null)
            {
                GameEntity record = _game.CreateEntity();
                record.AddDefeatedMobSpawnKey(key);
            }

            mob.isMobSpawnDeathRecorded = true;
        }

        private void AdvanceCountdown(GameEntity group, uint tick)
        {
            MobRespawnCountdownComponent countdown = group.mobRespawnCountdown;
            bool isPaused = group.mobSpawnBounds.Value.IsNearPlayers(_playerBuffer, PROTECTION_CHUNKS);
            uint elapsed = tick - countdown.UpdatedAtTick;
            int spent = isPaused ? 0 : (int)math.min(elapsed, (uint)countdown.RemainingTicks);
            int remaining = countdown.RemainingTicks - spent;
            group.ReplaceMobRespawnCountdown(remaining, tick, isPaused);

            if (remaining == 0 && isPaused == false)
                ClearGroup(group);
        }

        private void ClearGroup(GameEntity group)
        {
            MobSpawnKey key = group.mobSpawnGroupKey.Value;
            _defeated.GetEntities(_defeatedBuffer).Sort(_bySpawnKey);

            foreach (GameEntity record in _defeatedBuffer)
            {
                if (record.defeatedMobSpawnKey.Value.ToGroupKey() == key)
                    record.Destroy();
            }

            group.Destroy();
        }
    }
}
