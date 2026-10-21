using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour
{
    /// <summary>Собирает из компонентов существа снимок <see cref="MobSituation"/>, который читает мозг.</summary>
    public sealed class MobSituationReader
    {
        private readonly GameContext _game;
        private readonly MobSettings _settings;
        private readonly WorldSeed _seed;
        private readonly MobStrikeReachJudge _reach = new MobStrikeReachJudge();
        private readonly MobStrikeLeadFinder _strikeLead = new MobStrikeLeadFinder();
        private readonly ThrowableBodyFinder _throwableBodies;

        public MobSituationReader(GameContext game, MobSettings settings, WorldSeed seed)
        {
            _game = game;
            _settings = settings;
            _seed = seed;
            _throwableBodies = new ThrowableBodyFinder(game);
        }

        public MobSituation Read(GameEntity mob, MobSpeciesDefinition species, uint tick)
        {
            bool hasTarget = mob.hasMobTarget;
            bool seesTarget = hasTarget && mob.hasMobSight && mob.mobSight.NetworkId == mob.mobTarget.NetworkId;
            float3 targetPosition = float3.zero;

            if (seesTarget)
                targetPosition = mob.mobSight.Position;
            else if (hasTarget)
                targetPosition = mob.mobTarget.LastSeenPosition;

            uint readyAttacks = ReadyAttacksOf(mob, species, tick);

            return new MobSituation
            {
                Tick = tick,
                WorldSeed = _seed.Value,
                NetworkId = mob.networkId.Value,
                Position = mob.position.Value,
                HealthShare = HealthShareOf(mob),
                CombatPhase = mob.hasMobCombatPhase ? mob.mobCombatPhase.Value : (byte)0,
                HasHome = mob.hasMobHome,
                Home = mob.hasMobHome ? mob.mobHome.Value : float3.zero,
                HasTarget = hasTarget,
                SeesTarget = seesTarget,
                TargetPosition = targetPosition,
                StrikeLead = seesTarget ? StrikeLeadOf(mob, species, tick) : float3.zero,
                IsActing = mob.hasCombatActionState && mob.combatActionState.Value.ActionId != (ushort)CombatActionId.None,
                ChaseSpeedShare = ChaseSpeedShareOf(mob, species, tick, out float3 chaseCourse),
                ChaseCourse = chaseCourse,
                TargetNetworkId = hasTarget ? mob.mobTarget.NetworkId : 0u,
                TargetReach = hasTarget ? ReachOf(mob, targetPosition) : MobTargetReach.Unknown,
                StateEnteredAtTick = mob.mobBehaviourState.EnteredAtTick,
                CanStartAttack = readyAttacks != 0u,
                Attacks = species.Attacks,
                ReadyAttacks = readyAttacks,
                AttackReach = species.AttackReach,
                IsDrawingShot = IsDrawingShot(mob, tick),
                HasAttackPermission = PackAttackPermissionRules.HasPermission(mob),
                AttackWaitDistance = species.AttackWaitDistance,
                HasArrived = mob.isMobArrived,
                IsMoveBlocked = IsMoveBlocked(mob),
                IsFlying = mob.hasFlight,
                IsShotBlocked = mob.hasMobShotBlocked,
                ShotStepAside = mob.hasMobShotBlocked ? mob.mobShotBlocked.StepAside : float3.zero
            };
        }

        /// <summary>
        /// Строки таблицы, которые можно начать сейчас: не на откате, действие стартует в нынешнем положении,
        /// а строка с проверкой досягаемости ещё и видит врага в объёме удара. Бросок своего готов, только если его есть кого схватить.
        /// </summary>
        private uint ReadyAttacksOf(GameEntity mob, MobSpeciesDefinition species, uint tick)
        {
            uint ready = 0u;
            MobAttackCooldownBuffer cooldowns = mob.hasMobAttackCooldowns ? mob.mobAttackCooldowns.Value : default(MobAttackCooldownBuffer);
            int count = math.min(species.Attacks.Count, MobSpeciesDefinition.MAX_ATTACKS);

            for (int index = 0; index < count; index++)
            {
                MobAttackOption option = species.Attacks[index];
                bool isReady = option != null
                    && option.FitsCombatPhase(mob.hasMobCombatPhase ? mob.mobCombatPhase.Value : (byte)0)
                    && cooldowns.IsReadyAt(index, tick)
                    && MobAttackStarter.CanStart(mob, option.Action)
                    && IsInReachIfChecked(mob, option)
                    && HasBodyToGrabIfNeeded(mob, option);

                if (isReady)
                    ready |= 1u << index;
            }

            return ready;
        }

        private bool IsInReachIfChecked(GameEntity mob, MobAttackOption option)
        {
            if (option.IsReachChecked == false)
                return true;

            GameEntity target = mob.hasMobTarget ? LivingEntityFinder.Find(_game, mob.mobTarget.NetworkId) : null;

            return target != null && _reach.IsInReach(mob, target, option.Action, _settings.AttackStartMargin);
        }

        private bool HasBodyToGrabIfNeeded(GameEntity mob, MobAttackOption option)
        {
            if (ThrowableBodyFinder.TryGetGrab(option.Action, out GrabPackMemberCombatEffectData grab) == false)
                return true;

            return _throwableBodies.TryFind(mob, grab.HandPoint, grab.Reach, out _);
        }

        private float3 StrikeLeadOf(GameEntity mob, MobSpeciesDefinition species, uint tick)
        {
            GameEntity target = LivingEntityFinder.Find(_game, mob.mobTarget.NetworkId);

            return _strikeLead.LeadOf(mob, species, target, tick);
        }

        /// <remarks>
        /// Машина фаз пишет следующую фазу заранее: ход начинается с самой фазы. В фазе торможения доля
        /// гаснет ровно к концу фазы; ход по курсу идёт по зафиксированному курсу удара.
        /// </remarks>
        private static float ChaseSpeedShareOf(GameEntity mob, MobSpeciesDefinition species, uint tick, out float3 course)
        {
            course = float3.zero;
            bool hasAction = mob.hasCombatActionState && mob.combatActionState.Value.ActionId != (ushort)CombatActionId.None;

            if (hasAction == false)
                return 0f;

            CombatActionState action = mob.combatActionState.Value;
            bool hasStartedPhase = tick >= action.PhaseStartedAtTick;

            if (hasStartedPhase == false || species.TryGetAttackOf(action.DefinitionId, out MobAttackOption attack) == false)
                return 0f;

            CombatActionDefinition definition = attack.Action;
            CombatActionPhase phase = (CombatActionPhase)action.PhaseIndex;

            if (definition.ChasesIn(phase) == false)
                return 0f;

            if (definition.ChasesAlongCourse)
                course = math.mul(quaternion.RotateY(action.LockedYaw), new float3(0f, 0f, 1f));

            if (definition.SlowsChaseIn(phase) == false)
                return definition.ChaseSpeedShare;

            float phaseTicks = math.max(1f, action.PhaseEndsAtTick - action.PhaseStartedAtTick);
            float remainingShare = math.saturate((action.PhaseEndsAtTick - tick) / phaseTicks);

            return definition.ChaseSpeedShare * remainingShare;
        }

        private static bool IsDrawingShot(GameEntity mob, uint tick)
        {
            bool hasAimingAction = mob.hasMobAimPoint && mob.hasCombatActionState;

            if (hasAimingAction == false)
                return false;

            CombatActionState action = mob.combatActionState.Value;
            bool isWindup = action.PhaseIndex == (byte)CombatActionPhase.Windup;
            // Машина заранее записывает следующую фазу: последний тик натяжения ещё не выпустил стрелу.
            bool isBeforeRelease = action.PhaseIndex == (byte)CombatActionPhase.Active && tick < action.PhaseStartedAtTick;

            return isWindup || isBeforeRelease;
        }

        /// <summary>Конец недостижимого пути относится к нынешней цели движения, а не к старому запросу.</summary>
        private bool IsMoveBlocked(GameEntity mob)
        {
            bool hasEndedPath = mob.isMobArrived && mob.hasMobMoveGoal && mob.hasPath
                && mob.path.Failure == PathFailure.Unreachable;

            if (hasEndedPath == false)
                return false;

            return math.distance(mob.path.Goal, mob.mobMoveGoal.Point) <= _settings.RepathDistance;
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

        private static float HealthShareOf(GameEntity mob)
        {
            float max = mob.health.Max;

            return max > 0f ? mob.health.Current / max : 0f;
        }
    }
}
