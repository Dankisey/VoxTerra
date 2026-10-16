using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Actions;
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
        private readonly MobSettings _settings;
        private readonly WorldSeed _seed;

        public MobSituationReader(MobSettings settings, WorldSeed seed)
        {
            _settings = settings;
            _seed = seed;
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
