using _Project.Code.Shared.AI;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Pack;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour
{
    public sealed class MobTargetSelector
    {
        private readonly GameContext _game;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly MobAttackerHistory _mobAttackerHistory;
        private readonly MobChaseRange _mobChaseRange;
        private readonly MobTargetMemory _mobTargetMemory;
        private readonly TeamRelation _teamRelation;

        public MobTargetSelector(GameContext game,
            LivingEntityFinder livingEntityFinderDependency,
            MobAttackerHistory mobAttackerHistoryDependency,
            MobChaseRange mobChaseRangeDependency,
            MobTargetMemory mobTargetMemoryDependency,
            TeamRelation teamRelationDependency
        )
        {
            _livingEntityFinder = livingEntityFinderDependency;
            _mobAttackerHistory = mobAttackerHistoryDependency;
            _mobChaseRange = mobChaseRangeDependency;
            _mobTargetMemory = mobTargetMemoryDependency;
            _teamRelation = teamRelationDependency;
            _game = game;
        }

        public bool CanKeepCurrentTarget(GameEntity mob)
        {
            if (mob.hasMobTarget == false)
                return true;

            MobTargetComponent memory = mob.mobTarget;
            GameEntity target = _game.GetEntityWithNetworkId(memory.NetworkId);
            bool isAlive = _mobTargetMemory.CanRemember(target, memory.LastSeenTick);

            return isAlive && _teamRelation.AreEnemies(mob, target);
        }

        public MobTargetChoice Choose(GameEntity mob, MobBehaviourDefinition behaviour, uint tick)
        {
            GameEntity seenEnemy = SeenEnemyOf(mob, behaviour);
            bool seesAttacker = seenEnemy != null && _mobAttackerHistory.TryFind(mob, seenEnemy, out _);

            if (seesAttacker)
                return SightOf(mob, seenEnemy, tick);

            if (TryChooseRememberedAttacker(mob, behaviour, tick, out MobTargetChoice attacker))
                return attacker;

            if (seenEnemy != null)
                return SightOf(mob, seenEnemy, tick);

            if (TryChoosePackAlert(mob, behaviour, tick, out MobTargetChoice alert))
                return alert;

            return ChooseFromOwnMemory(mob, behaviour, tick);
        }

        private GameEntity SeenEnemyOf(GameEntity mob, MobBehaviourDefinition behaviour)
        {
            GameEntity seen = mob.hasMobSight ? _livingEntityFinder.Find(_game, mob.mobSight.NetworkId) : null;
            bool isHostileSight = seen != null && _teamRelation.AreEnemies(mob, seen)
                && _mobChaseRange.IsWithinDistance(mob, seen, behaviour);

            return isHostileSight ? seen : null;
        }

        private MobTargetChoice SightOf(GameEntity mob, GameEntity seen, uint tick)
        {
            return new MobTargetChoice(mob.mobSight.NetworkId, mob.mobSight.Position, tick, IsProvokedBy(mob, seen));
        }

        private bool TryChooseRememberedAttacker(GameEntity mob, MobBehaviourDefinition behaviour, uint tick, out MobTargetChoice choice)
        {
            choice = new MobTargetChoice(MobTargetChoiceKind.Keep);

            if (mob.hasMobAttackers == false)
                return false;

            MobAttackerMemory nearest = default;
            bool hasNearest = false;
            float nearestDistanceSquared = float.MaxValue;

            foreach (MobAttackerMemory memory in mob.mobAttackers.Value)
            {
                if (CanChooseAttacker(mob, behaviour, tick, memory) == false)
                    continue;

                float distanceSquared = math.distancesq(mob.position.Value, memory.Position);
                bool isFarther = distanceSquared > nearestDistanceSquared;
                bool losesTie = hasNearest && distanceSquared == nearestDistanceSquared && memory.NetworkId >= nearest.NetworkId;

                if (isFarther || losesTie)
                    continue;

                nearest = memory;
                hasNearest = true;
                nearestDistanceSquared = distanceSquared;
            }

            if (hasNearest == false)
                return false;

            GameEntity chosen = _livingEntityFinder.Find(_game, nearest.NetworkId);
            bool isTracked = tick - nearest.LastKnownPositionTick <= (uint)behaviour.TrackLostTargetTicks;
            float3 position = isTracked && chosen.hasPosition ? chosen.position.Value : nearest.Position;
            choice = new MobTargetChoice(nearest.NetworkId, position, nearest.LastKnownPositionTick, nearest.IsProvoked);
            bool clearsIgnore = mob.hasMobIgnoredTarget && mob.mobIgnoredTarget.NetworkId == nearest.NetworkId;

            if (clearsIgnore)
                choice = choice.WithIgnoreCleared();

            return true;
        }

        private bool CanChooseAttacker(GameEntity mob, MobBehaviourDefinition behaviour, uint tick, MobAttackerMemory memory)
        {
            GameEntity attacker = _livingEntityFinder.Find(_game, memory.NetworkId);
            bool isAlive = _mobTargetMemory.CanRemember(attacker, memory.LastHitTick);
            bool isFresh = tick - memory.LastKnownPositionTick <= (uint)behaviour.ForgetTargetAfterTicks;
            bool isIgnored = IsIgnored(mob, memory.NetworkId, tick);
            bool hasNewHit = memory.LastHitTick > mob.mobBehaviourState.EnteredAtTick;
            bool isNoticeable = isIgnored == false || hasNewHit;

            return isAlive && isFresh && isNoticeable
                && IsHostile(mob, attacker, memory.IsProvoked)
                && _mobChaseRange.IsWithinDistance(mob, attacker, behaviour);
        }

        private bool TryChoosePackAlert(GameEntity mob, MobBehaviourDefinition behaviour, uint tick, out MobTargetChoice choice)
        {
            choice = new MobTargetChoice(MobTargetChoiceKind.Keep);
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
            bool isIgnored = IsIgnored(mob, alert.NetworkId, tick);
            GameEntity target = _livingEntityFinder.Find(_game, alert.NetworkId);
            bool isTargetAlive = _mobTargetMemory.CanRemember(target, alert.SeenAtTick) && IsHostile(mob, target, alert.IsProvoked);
            bool isInChaseRange = _mobChaseRange.IsWithinDistance(mob, target, behaviour);
            bool isClearedProvocation = alert.IsProvoked && mob.hasMobAttackers
                && alert.SeenAtTick <= mob.mobAttackers.ClearedAtTick;

            if (isFresh == false || isNewer == false || isIgnored || isTargetAlive == false || isInChaseRange == false || isClearedProvocation)
                return false;

            choice = new MobTargetChoice(alert.NetworkId, alert.Position, alert.SeenAtTick, IsProvokedBy(mob, target));

            return true;
        }

        private MobTargetChoice ChooseFromOwnMemory(GameEntity mob, MobBehaviourDefinition behaviour, uint tick)
        {
            if (mob.hasMobTarget == false)
                return new MobTargetChoice(MobTargetChoiceKind.Keep);

            MobTargetComponent target = mob.mobTarget;
            GameEntity hunted = _livingEntityFinder.Find(_game, target.NetworkId);
            uint ticksUnseen = tick - target.LastSeenTick;
            bool isForgotten = ticksUnseen > (uint)behaviour.ForgetTargetAfterTicks;
            bool isInChaseRange = _mobChaseRange.IsWithinDistance(mob, hunted, behaviour);

            if (hunted == null || isForgotten || isInChaseRange == false || _teamRelation.AreEnemies(mob, hunted) == false)
                return new MobTargetChoice(MobTargetChoiceKind.Forget);

            bool isStillTracked = ticksUnseen <= (uint)behaviour.TrackLostTargetTicks && hunted.hasPosition;

            if (isStillTracked)
                return new MobTargetChoice(target.NetworkId, hunted.position.Value, target.LastSeenTick, target.IsProvoked);

            return new MobTargetChoice(MobTargetChoiceKind.Keep);
        }

        private bool IsIgnored(GameEntity mob, uint networkId, uint tick)
        {
            return mob.hasMobIgnoredTarget && mob.mobIgnoredTarget.NetworkId == networkId
                && tick < mob.mobIgnoredTarget.UntilTick;
        }

        private bool IsHostile(GameEntity mob, GameEntity other, bool isProvoked)
        {
            if (isProvoked)
                return _teamRelation.AreAllies(mob, other) == false;

            return _teamRelation.AreEnemies(mob, other);
        }

        private bool IsProvokedBy(GameEntity mob, GameEntity enemy)
        {
            return _teamRelation.AreEnemiesBySide(mob, enemy) == false;
        }
    }
}
