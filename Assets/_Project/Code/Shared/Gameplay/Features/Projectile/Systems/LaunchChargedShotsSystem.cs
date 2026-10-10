using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile.Systems
{
    /// <summary>Выпускает выстрелы из заряда — стрелу лука — в тик, когда срабатывает их инструкция.</summary>
    /// <remarks>
    /// Инструкцию «выпуск + 0» у выстрела лука исполняет эта система, а не общий выпуск эффектов:
    /// скорость и сила стрелы берутся из заряда, которого у эмиттера нет. Стоит она там же, где
    /// стрела выпускалась всегда, поэтому порядок запросов урона в тике не изменился.
    ///
    /// Стрела рождается в тике выпуска, заявленном игроком, и догоняется до текущего тика
    /// по историческим позам целей — так попадание считается там, где игрок их видел.
    /// Вылет считает <see cref="ProjectileLaunch"/> — та же формула, по которой владелец уже
    /// показал стрелу у себя, а догон — тот же шаг, что живой полёт (<see cref="ProjectileFlight"/>).
    /// </remarks>
    public sealed class LaunchChargedShotsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const ushort NO_DEFINITION = 0;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;
        private readonly ProjectileFlight _flight;
        private readonly IGroup<GameEntity> _sources;
        private readonly IGroup<GameEntity> _targets;
        private readonly List<GameEntity> _sourceBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _targetBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<ChargedShotCombatEffectData> _firingShots = new List<ChargedShotCombatEffectData>(ProjectilePredictionKey.MAX_PROJECTILES_PER_ACTION);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public LaunchChargedShotsSystem(Contexts contexts, IWorld world, CombatCatalog catalog, ICombatHistory history)
        {
            _game = contexts.game;
            _world = world;
            _catalog = catalog;
            _history = history;
            _flight = new ProjectileFlight(_game, world, catalog);
            _sources = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Input, GameMatcher.CombatActionState, GameMatcher.CanPerformCombatActions));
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
                LaunchIfReleasedThisTick(source, targets, tick);
        }

        private void LaunchIfReleasedThisTick(GameEntity source, List<GameEntity> targets, uint tick)
        {
            CombatActionState action = source.combatActionState.Value;

            if (action.DefinitionId == NO_DEFINITION)
                return;

            CombatActionDefinition definition = _catalog.Definitions.ActionById(action.DefinitionId);
            uint releaseTick = ActionStepTiming.JudgedTickOf(source, tick);

            if (definition == null || CollectFiringShots(definition, action, releaseTick) == 0)
                return;

            if (TryAcceptRelease(source, definition, releaseTick, tick) == false)
                return;

            float charge = ChargedShots.ChargeAtRelease(definition, action);

            for (int ordinal = 0; ordinal < _firingShots.Count; ordinal++)
            {
                ChargedShotCombatEffectData shot = _firingShots[ordinal];
                GameEntity projectile = CreateShot(source, shot, charge, ordinal, releaseTick);
                _flight.CatchUp(projectile, shot.Projectile, targets, _history, releaseTick, tick);
            }
        }

        /// <remarks>
        /// Номер выстрела в действии — его место среди выстрелов инструкций, срабатывающих в этот тик,
        /// в порядке инструкций и их эффектов: так же их нумерует владелец.
        /// </remarks>
        private int CollectFiringShots(CombatActionDefinition definition, CombatActionState action, uint releaseTick)
        {
            _firingShots.Clear();

            foreach (ActionInstructionData instruction in definition.Instructions)
            {
                bool firesNow = ChargedShots.AreIn(instruction)
                    && ActionTriggerClock.FiresAt(instruction.Trigger, definition, action, releaseTick);

                if (firesNow == false)
                    continue;

                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (ChargedShots.IsLaunch(effect))
                        _firingShots.Add((ChargedShotCombatEffectData)effect);
                }
            }

            return _firingShots.Count;
        }

        /// <remarks>
        /// Порядок проверок важен: <c>TryAcceptAction</c> запоминает принятое действие,
        /// поэтому зовётся только после того, как выпуск прошёл дешёвые проверки.
        /// </remarks>
        private bool TryAcceptRelease(GameEntity source, CombatActionDefinition definition, uint releaseTick, uint tick)
        {
            CombatActionState action = source.combatActionState.Value;
            bool isFromFuture = releaseTick > tick;
            uint chargeTicks = ActionCharge.TicksAtRelease(ActionInputRules.ChargeOf(definition), action);

            if (isFromFuture || ActionInputRules.IsCancelledOnRelease(definition, chargeTicks))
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
        /// по команде, пришедшей раньше, и у идущего лучника уводила бы точку вылета назад.
        /// </remarks>
        private GameEntity CreateShot(GameEntity source, ChargedShotCombatEffectData shot, float charge, int ordinal, uint releaseTick)
        {
            CombatActionState action = source.combatActionState.Value;
            ProjectileDefinition projectileDefinition = shot.Projectile;
            ProjectileLaunch launch = ProjectileLaunch.OfChargedShot(
                _world,
                _catalog.Aim,
                shot,
                charge,
                source.position.Value,
                source.capsuleShape.Height,
                source.input.Value
            );
            uint lifetimeEndsAtTick = releaseTick + (uint)projectileDefinition.LifetimeTicks;
            float damageMultiplier = ChargedShots.DamageMultiplierOf(shot, charge);

            GameEntity projectile = _game.CreateEntity();
            projectile.AddPosition(launch.Position);
            projectile.AddVelocity(launch.Velocity);
            projectile.AddProjectile(
                projectileDefinition.Id,
                source.networkId.Value,
                ProjectilePredictionKey.OfAction(action.ActionInstanceId, ordinal),
                releaseTick,
                lifetimeEndsAtTick,
                damageMultiplier,
                math.length(launch.Velocity)
            );

            return projectile;
        }
    }
}
