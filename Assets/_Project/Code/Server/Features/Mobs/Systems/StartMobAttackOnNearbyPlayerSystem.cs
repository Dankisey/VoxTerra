using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Server.Features.Mobs.Systems
{
    /// <summary>
    /// <b>Временный отладочный водитель</b>: стоящее существо кусает ближайшего живого игрока-врага
    /// в досягаемости, как только его действие свободно.
    /// </summary>
    /// <remarks>
    /// Нужен, чтобы проверить удар моба до поведения; на шаге 7 вехи M7 его заменит состояние «атака».
    /// Невидимого не выбирает: это правило чужого ИИ (<see cref="CombatInvisibility.IsHidden"/>), и
    /// водитель уже им пользуется. Существа и игроки идут по <c>NetworkId</c>, равные расстояния
    /// разводит тоже он: от порядка зависит, кого укусят.
    /// </remarks>
    public sealed class StartMobAttackOnNearbyPlayerSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _mobBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _playerBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly MobSettings _settings;
        private readonly CombatCatalogData _definitions;
        private readonly IGroup<GameEntity> _mobs;
        private readonly IGroup<GameEntity> _players;

        public StartMobAttackOnNearbyPlayerSystem(Contexts contexts, MobSettings settings, CombatCatalog catalog)
        {
            _game = contexts.game;
            _settings = settings;
            _definitions = catalog.Definitions;
            _mobs = _game.GetGroup(GameMatcher.AllOf(
                    GameMatcher.Mob,
                    GameMatcher.NetworkId,
                    GameMatcher.Position,
                    GameMatcher.MobSpeciesId,
                    GameMatcher.CombatActionState,
                    GameMatcher.CanPerformCombatActions
                )
            );
            _players = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Player, GameMatcher.NetworkId, GameMatcher.Position)
                .NoneOf(GameMatcher.Dead)
            );
        }

        public void Execute()
        {
            List<GameEntity> mobs = _mobs.GetEntities(_mobBuffer);

            if (mobs.Count == 0)
                return;

            List<GameEntity> players = _players.GetEntities(_playerBuffer);
            mobs.Sort(_byNetworkId);
            players.Sort(_byNetworkId);

            uint tick = (uint)_game.simulationTick.Value;

            foreach (GameEntity mob in mobs)
                TryBiteNearestPlayer(mob, players, tick);
        }

        private void TryBiteNearestPlayer(GameEntity mob, List<GameEntity> players, uint tick)
        {
            MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);

            if (species == null)
                return;

            GameEntity target = NearestEnemyWithin(mob, species.AttackStartDistance, players, tick);

            if (target == null)
                return;

            float3 towardsTarget = target.position.Value - mob.position.Value;
            float yaw = math.atan2(towardsTarget.x, towardsTarget.z);

            MobAttackStarter.TryStart(mob, species.Attack, tick, yaw);
        }

        /// <remarks>Строго ближе — раньше; при равенстве остаётся тот, у кого номер меньше: игроки уже отсортированы.</remarks>
        private GameEntity NearestEnemyWithin(GameEntity mob, float distance, List<GameEntity> players, uint tick)
        {
            GameEntity nearest = null;
            float nearestDistanceSquared = distance * distance;

            foreach (GameEntity player in players)
            {
                bool isEligible = TeamRelation.AreAllies(mob, player) == false
                    && CombatInvisibility.IsHidden(player, _definitions, tick) == false;

                if (isEligible == false)
                    continue;

                float distanceSquared = math.distancesq(mob.position.Value, player.position.Value);

                if (distanceSquared > nearestDistanceSquared)
                    continue;

                bool isCloser = nearest == null || distanceSquared < nearestDistanceSquared;

                if (isCloser == false)
                    continue;

                nearest = player;
                nearestDistanceSquared = distanceSquared;
            }

            return nearest;
        }
    }
}
