using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.World;

namespace _Project.Code.Shared.Gameplay.Features.Projectile.Systems
{
    /// <summary>Создаёт стрелу по единственной команде, которая перевела лук в выпуск.</summary>
    /// <remarks>
    /// Стрела рождается в тике выпуска, заявленном игроком, и догоняется до текущего тика
    /// по историческим позам целей — так попадание считается там, где игрок их видел.
    /// Вылет считает <see cref="ProjectileLaunch"/> — та же формула, по которой владелец уже
    /// показал стрелу у себя, а догон — тот же шаг, что живой полёт (<see cref="ProjectileFlight"/>).
    /// </remarks>
    public sealed class SpawnReleasedBowProjectilesSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;
        private readonly ProjectileFlight _flight;
        private readonly IGroup<GameEntity> _sources;
        private readonly IGroup<GameEntity> _targets;
        private readonly List<GameEntity> _sourceBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _targetBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public SpawnReleasedBowProjectilesSystem(Contexts contexts, IWorld world, CombatCatalog catalog, ICombatHistory history)
        {
            _game = contexts.game;
            _world = world;
            _catalog = catalog;
            _history = history;
            _flight = new ProjectileFlight(_game, world, catalog);
            _sources = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Input, GameMatcher.CombatActionState).NoneOf(GameMatcher.Dead));
            _targets = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Health).NoneOf(GameMatcher.Dead));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> sources = _sources.GetEntities(_sourceBuffer);
            List<GameEntity> targets = _targets.GetEntities(_targetBuffer);
            sources.Sort(_byNetworkId);
            targets.Sort(_byNetworkId);

            foreach (GameEntity source in sources)
                SpawnIfReleasedThisTick(source, targets, tick);
        }

        private void SpawnIfReleasedThisTick(GameEntity source, List<GameEntity> targets, uint tick)
        {
            if (IsReleasedByThisCommand(source) == false)
                return;

            BowWeaponDefinition bow = _catalog.Definitions.BowWeaponById((ushort)CombatActionId.Bow);
            ProjectileDefinition arrowDefinition = bow == null ? null : bow.Projectile;

            if (arrowDefinition == null)
                return;

            uint releaseTick = source.input.Value.ClaimedTick;

            if (TryAcceptRelease(source, bow, releaseTick, tick) == false)
                return;

            GameEntity arrow = CreateArrow(source, bow, arrowDefinition, releaseTick);
            _flight.CatchUp(arrow, arrowDefinition, targets, _history, releaseTick, tick);
        }

        private static bool IsReleasedByThisCommand(GameEntity source)
        {
            CombatActionStateComponent action = source.combatActionState;
            bool isBow = action.ActionId == (ushort)CombatActionId.Bow;
            bool isRelease = action.PhaseIndex == (byte)CombatActionPhase.Release;
            bool hasReleaseStartedThisCommand = action.PhaseStartedAtTick == source.input.Value.ClaimedTick;

            return isBow && isRelease && hasReleaseStartedThisCommand;
        }

        /// <remarks>
        /// Порядок проверок важен: <c>TryAcceptAction</c> запоминает принятое действие,
        /// поэтому зовётся только после того, как выпуск прошёл дешёвые проверки.
        /// </remarks>
        private bool TryAcceptRelease(GameEntity source, BowWeaponDefinition bow, uint releaseTick, uint tick)
        {
            CombatActionStateComponent action = source.combatActionState;
            bool isFromFuture = releaseTick > tick;

            if (isFromFuture || BowMath.IsReleasedEarly(bow, action.ClaimedTick, releaseTick))
                return false;

            if (_history == null)
                return true;

            uint sourceNetworkId = source.networkId.Value;
            bool isAccepted = _history.TryAcceptAction(tick, sourceNetworkId, action.ActionInstanceId, releaseTick, action.RequestId);

            if (isAccepted == false)
                return false;

            return _history.TryGetPose(releaseTick, sourceNetworkId, out _);
        }

        /// <remarks>
        /// Стрелок стоит там, где его оставил шаг этой самой команды, — ровно там, где его
        /// видел владелец. Поза из истории на тике выпуска для него не годится: она снята
        /// по команде, пришедшей раньше, и у идущего лучника уводила точку вылета назад.
        /// </remarks>
        private GameEntity CreateArrow(GameEntity source, BowWeaponDefinition bow, ProjectileDefinition arrowDefinition, uint releaseTick)
        {
            CombatActionStateComponent action = source.combatActionState;
            ProjectileLaunch launch = ProjectileLaunch.OfArrow(
                _world,
                _catalog.Aim,
                bow,
                arrowDefinition,
                source.position.Value,
                source.capsuleShape.Height,
                action.ClaimedTick,
                source.input.Value
            );
            uint lifetimeEndsAtTick = releaseTick + (uint)arrowDefinition.LifetimeTicks;
            float damageMultiplier = BowMath.DamageMultiplier(bow, action.ClaimedTick, releaseTick);

            GameEntity arrow = _game.CreateEntity();
            arrow.AddPosition(launch.Position);
            arrow.AddVelocity(launch.Velocity);
            arrow.AddProjectile(
                arrowDefinition.Id,
                source.networkId.Value,
                ProjectilePredictionKey.OfBowArrow(action.ActionInstanceId),
                releaseTick,
                lifetimeEndsAtTick,
                damageMultiplier
            );

            return arrow;
        }
    }
}
