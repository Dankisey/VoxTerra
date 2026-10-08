using _Project.Code.Shared.AI;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems
{
    /// <summary>Решает за существ, которым пришёл срок: обновляет память о враге, спрашивает мозг и записывает намерения.</summary>
    /// <remarks>
    /// Единственный владелец состояния поведения, памяти о враге и точки, куда идти. Сам граф —
    /// в <see cref="MobBrain"/>; здесь только «снять данные — применить решение». Атаку не стартует:
    /// оставляет <c>MobAttackSelfRequest</c>, и её начинает <see cref="StartRequestedMobAttacksSystem"/>.
    /// Решения существ друг от друга не зависят, поэтому порядок обхода не важен.
    /// </remarks>
    public sealed class DecideMobBehaviourSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly MobSettings _settings;
        private readonly MobBrain _brain;
        private readonly WorldSeed _seed;

        public DecideMobBehaviourSystem(Contexts contexts, MobSettings settings, MobBrain brain, WorldSeed seed)
            : base(contexts.game, GameMatcher.AllOf(
                    GameMatcher.Mob,
                    GameMatcher.NetworkId,
                    GameMatcher.MobSpeciesId,
                    GameMatcher.MobBehaviourState,
                    GameMatcher.Position,
                    GameMatcher.Health
                )
                .NoneOf(GameMatcher.Dead)
            )
        {
            _game = contexts.game;
            _settings = settings;
            _brain = brain;
            _seed = seed;
        }

        protected override void Execute(GameEntity mob)
        {
            uint tick = (uint)_game.simulationTick.Value;
            MobBehaviourStateComponent state = mob.mobBehaviourState;
            ForgetInvalidTarget(mob);

            if (tick < state.NextDecisionTick)
                return;

            MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);
            MobBehaviourDefinition behaviour = species?.Behaviour;

            if (behaviour == null || behaviour.StateCount == 0)
                return;

            RememberTarget(mob, behaviour, tick);

            MobSituation situation = SituationOf(mob, species, tick);
            MobDecision decision = _brain.Decide(behaviour, state.StateIndex, state.EnteredAtTick, situation);

            Apply(mob, decision, tick);
        }

        private void ForgetInvalidTarget(GameEntity mob)
        {
            if (mob.hasMobTarget == false)
                return;

            MobTargetComponent memory = mob.mobTarget;
            GameEntity target = _game.GetEntityWithNetworkId(memory.NetworkId);

            if (MobTargetMemory.CanRemember(target, memory.LastSeenTick) == false)
                ForgetTarget(mob);
        }

        /// <summary>
        /// Видит — запоминает, где враг; ударили — запоминает ударившего; стая оповестила — помнит её врага;
        /// только что потерял — ещё чует, где враг;
        /// давно не видел, враг мёртв или вышел за горизонтальную дальность погони — забывает.
        /// </summary>
        private void RememberTarget(GameEntity mob, MobBehaviourDefinition behaviour, uint tick)
        {
            if (_brain.IgnoresEnemies(behaviour, mob.mobBehaviourState.StateIndex))
            {
                ForgetTarget(mob);

                return;
            }

            GameEntity seen = mob.hasMobSight ? LivingEntityFinder.Find(_game, mob.mobSight.NetworkId) : null;
            bool hasHostileSight = seen != null && TeamRelation.AreEnemies(mob, seen)
                && MobChaseRange.IsWithinDistance(mob, seen, behaviour);

            if (hasHostileSight)
            {
                mob.ReplaceMobTarget(mob.mobSight.NetworkId, mob.mobSight.Position, tick);

                return;
            }

            if (TryRememberAttacker(mob, behaviour, tick))
                return;

            if (TryRememberPackTarget(mob, behaviour, tick))
                return;

            if (mob.hasMobTarget == false)
                return;

            MobTargetComponent target = mob.mobTarget;
            GameEntity hunted = LivingEntityFinder.Find(_game, target.NetworkId);
            uint ticksUnseen = tick - target.LastSeenTick;
            bool isForgotten = ticksUnseen > (uint)behaviour.ForgetTargetAfterTicks;
            bool isInChaseRange = MobChaseRange.IsWithinDistance(mob, hunted, behaviour);

            if (hunted == null || isForgotten || isInChaseRange == false || TeamRelation.AreEnemies(mob, hunted) == false)
            {
                ForgetTarget(mob);

                return;
            }

            // Короткое чутьё (пользователь 2026-10-05): только что потерянного за углом врага существо ещё знает,
            // где он на самом деле. Срок забывания считается от взгляда, а не от чутья.
            bool isStillTracked = ticksUnseen <= (uint)behaviour.TrackLostTargetTicks && hunted.hasPosition;

            if (isStillTracked)
                mob.ReplaceMobTarget(target.NetworkId, hunted.position.Value, target.LastSeenTick);
        }

        /// <remarks>
        /// Удар берётся, только если он свежее последнего взгляда на врага и ещё не забыт: иначе давний удар
        /// снова и снова возвращал бы забытого врага. Ударивший — цель с местом, где он стоял при ударе.
        /// </remarks>
        private bool TryRememberAttacker(GameEntity mob, MobBehaviourDefinition behaviour, uint tick)
        {
            if (mob.hasMobAttackedBy == false)
                return false;

            MobAttackedByComponent attack = mob.mobAttackedBy;
            bool isFresh = tick - attack.Tick <= (uint)behaviour.ForgetTargetAfterTicks;
            bool isNewer = mob.hasMobTarget == false || attack.Tick > mob.mobTarget.LastSeenTick;
            GameEntity attacker = LivingEntityFinder.Find(_game, attack.NetworkId);
            bool isAttackerAlive = MobTargetMemory.CanRemember(attacker, attack.Tick) && TeamRelation.AreEnemies(mob, attacker);
            bool isInChaseRange = MobChaseRange.IsWithinDistance(mob, attacker, behaviour);

            if (isFresh == false || isNewer == false || isAttackerAlive == false || isInChaseRange == false)
                return false;

            mob.ReplaceMobTarget(attack.NetworkId, attack.Position, attack.Tick);

            // Ударивший, которого существо сдалось искать, снова интересен: удар возвращает погоню.
            bool wasIgnored = mob.hasMobIgnoredTarget && mob.mobIgnoredTarget.NetworkId == attack.NetworkId;

            if (wasIgnored)
                mob.RemoveMobIgnoredTarget();

            return true;
        }

        /// <remarks>Оповещение сохраняет тик исходного взгляда: чтение соседями не продлевает память всей стаи.</remarks>
        private bool TryRememberPackTarget(GameEntity mob, MobBehaviourDefinition behaviour, uint tick)
        {
            bool hasPack = mob.hasMobPackId && mob.mobPackId.Value != MobSpawn.NO_PACK;

            if (hasPack == false)
                return false;

            GameEntity pack = _game.GetEntityWithPackId(mob.mobPackId.Value);
            bool hasAlert = pack != null && pack.isEnabled && pack.hasPackTarget;

            if (hasAlert == false)
                return false;

            PackTargetComponent alert = pack.packTarget;
            bool isFresh = tick - alert.SeenAtTick <= (uint)behaviour.ForgetTargetAfterTicks;
            bool isNewer = mob.hasMobTarget == false || alert.SeenAtTick > mob.mobTarget.LastSeenTick;
            bool isIgnored = mob.hasMobIgnoredTarget && mob.mobIgnoredTarget.NetworkId == alert.NetworkId
                && tick < mob.mobIgnoredTarget.UntilTick;
            GameEntity target = LivingEntityFinder.Find(_game, alert.NetworkId);
            bool isTargetAlive = MobTargetMemory.CanRemember(target, alert.SeenAtTick) && TeamRelation.AreEnemies(mob, target);
            bool isInChaseRange = MobChaseRange.IsWithinDistance(mob, target, behaviour);

            if (isFresh == false || isNewer == false || isIgnored || isTargetAlive == false || isInChaseRange == false)
                return false;

            mob.ReplaceMobTarget(alert.NetworkId, alert.Position, alert.SeenAtTick);

            return true;
        }

        private MobSituation SituationOf(GameEntity mob, MobSpeciesDefinition species, uint tick)
        {
            bool hasTarget = mob.hasMobTarget;
            bool seesTarget = hasTarget && mob.hasMobSight && mob.mobSight.NetworkId == mob.mobTarget.NetworkId;
            float3 targetPosition = float3.zero;

            if (seesTarget)
                targetPosition = mob.mobSight.Position;
            else if (hasTarget)
                targetPosition = mob.mobTarget.LastSeenPosition;

            return new MobSituation
            {
                Tick = tick,
                WorldSeed = _seed.Value,
                NetworkId = mob.networkId.Value,
                Position = mob.position.Value,
                HealthShare = HealthShareOf(mob),
                HasHome = mob.hasMobHome,
                Home = mob.hasMobHome ? mob.mobHome.Value : float3.zero,
                HasTarget = hasTarget,
                SeesTarget = seesTarget,
                TargetPosition = targetPosition,
                TargetNetworkId = hasTarget ? mob.mobTarget.NetworkId : 0u,
                TargetReach = hasTarget ? ReachOf(mob, targetPosition) : MobTargetReach.Unknown,
                StateEnteredAtTick = mob.mobBehaviourState.EnteredAtTick,
                CanStartAttack = MobAttackStarter.CanStart(mob, species.Attack),
                HasAttackPermission = PackAttackPermissionRules.HasPermission(mob),
                AttackWaitDistance = species.AttackWaitDistance,
                HasArrived = mob.isMobArrived,
                IsFlying = mob.hasFlight
            };
        }

        /// <summary>Доходит ли до врага последний путь — если он искался к врагу, а не к другой точке.</summary>
        private MobTargetReach ReachOf(GameEntity mob, float3 targetPosition)
        {
            bool isPathToTarget = mob.hasPath && math.distance(mob.path.Goal, targetPosition) <= _settings.RepathDistance;

            if (isPathToTarget == false)
                return MobTargetReach.Unknown;

            bool isFlightSearchLimited = mob.hasFlight && mob.path.Failure == PathFailure.NodeLimit;

            if (isFlightSearchLimited)
                return MobTargetReach.Unknown;

            return mob.path.ReachesGoal ? MobTargetReach.Reachable : MobTargetReach.Unreachable;
        }

        private static void Apply(GameEntity mob, MobDecision decision, uint tick)
        {
            mob.ReplaceMobBehaviourState(decision.StateIndex, decision.EnteredAtTick, decision.NextDecisionTick);

            if (decision.ForgetsTarget)
                ForgetTarget(mob);

            ApplyMove(mob, decision);
            ApplyLook(mob, decision);

            if (decision.WantsAttack)
                mob.ReplaceMobAttackSelfRequest(decision.AttackYaw);

            bool changesStatuses = decision.ApplyStatusId != 0 || decision.DispelStatusId != 0;

            if (changesStatuses)
                mob.ReplaceMobStatusSelfRequest(decision.ApplyStatusId, decision.DispelStatusId);

            if (decision.HealsFully)
                mob.isMobFullHealSelfRequest = true;

            if (decision.IgnoredTargetId != 0u)
                mob.ReplaceMobIgnoredTarget(decision.IgnoredTargetId, tick + (uint)decision.IgnoreTicks);
        }

        private static void ApplyMove(GameEntity mob, MobDecision decision)
        {
            switch (decision.Move)
            {
                case MobMoveOrder.Stop:
                    if (mob.hasMobMoveGoal)
                        mob.RemoveMobMoveGoal();

                    break;

                case MobMoveOrder.GoTo:
                    mob.ReplaceMobMoveGoal(decision.Goal, decision.SpeedShare, decision.StopDistance);

                    break;
            }
        }

        private static void ApplyLook(GameEntity mob, MobDecision decision)
        {
            if (decision.HasLookGoal)
                mob.ReplaceMobLookGoal(decision.LookGoal, decision.LooksWhileMoving);
            else if (mob.hasMobLookGoal)
                mob.RemoveMobLookGoal();
        }

        private static void ForgetTarget(GameEntity mob)
        {
            if (mob.hasMobTarget)
                mob.RemoveMobTarget();
        }

        private static float HealthShareOf(GameEntity mob)
        {
            float max = mob.health.Max;

            return max > 0f ? mob.health.Current / max : 0f;
        }
    }
}
