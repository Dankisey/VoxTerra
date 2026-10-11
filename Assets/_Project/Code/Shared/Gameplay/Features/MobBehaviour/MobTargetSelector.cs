using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Pack;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour
{
    /// <summary>Выбирает, какого врага существу помнить, из зрения, личных нападавших, сигнала стаи и прежней памяти.</summary>
    /// <remarks>
    /// Только читает сущности и отвечает выбором: память пишет <c>DecideMobBehaviourSystem</c>.
    /// Личная провокация живёт в нападавших до полного лечения, стайная — по обычному сроку памяти.
    /// </remarks>
    public sealed class MobTargetSelector
    {
        private readonly GameContext _game;

        public MobTargetSelector(GameContext game)
        {
            _game = game;
        }

        /// <summary>Можно ли держать нынешнюю память: враг жив в той же жизни и всё ещё враг.</summary>
        public bool CanKeepCurrentTarget(GameEntity mob)
        {
            if (mob.hasMobTarget == false)
                return true;

            MobTargetComponent memory = mob.mobTarget;
            GameEntity target = _game.GetEntityWithNetworkId(memory.NetworkId);
            bool isAlive = MobTargetMemory.CanRemember(target, memory.LastSeenTick);

            return isAlive && TeamRelation.AreEnemies(mob, target);
        }

        /// <remarks>
        /// Порядок: видимый нападавший, нападавший по памяти, видимый враг, сигнал стаи, прежняя память.
        /// Отметка удара переживает забывание места, поэтому вновь увиденный нападавший снова первый.
        /// </remarks>
        public MobTargetChoice Choose(GameEntity mob, MobBehaviourDefinition behaviour, uint tick)
        {
            GameEntity seenEnemy = SeenEnemyOf(mob, behaviour);
            bool seesAttacker = seenEnemy != null && MobAttackerHistory.TryFind(mob, seenEnemy, out _);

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
            GameEntity seen = mob.hasMobSight ? LivingEntityFinder.Find(_game, mob.mobSight.NetworkId) : null;
            bool isHostileSight = seen != null && TeamRelation.AreEnemies(mob, seen)
                && MobChaseRange.IsWithinDistance(mob, seen, behaviour);

            return isHostileSight ? seen : null;
        }

        private static MobTargetChoice SightOf(GameEntity mob, GameEntity seen, uint tick)
        {
            return MobTargetChoice.Remember(mob.mobSight.NetworkId, mob.mobSight.Position, tick, IsProvokedBy(mob, seen));
        }

        private bool TryChooseRememberedAttacker(GameEntity mob, MobBehaviourDefinition behaviour, uint tick, out MobTargetChoice choice)
        {
            choice = MobTargetChoice.Keep;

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

            GameEntity chosen = LivingEntityFinder.Find(_game, nearest.NetworkId);
            bool isTracked = tick - nearest.Tick <= (uint)behaviour.TrackLostTargetTicks;
            float3 position = isTracked && chosen.hasPosition ? chosen.position.Value : nearest.Position;
            choice = MobTargetChoice.Remember(nearest.NetworkId, position, nearest.Tick, nearest.IsProvoked);
            bool clearsIgnore = mob.hasMobIgnoredTarget && mob.mobIgnoredTarget.NetworkId == nearest.NetworkId;

            if (clearsIgnore)
                choice = choice.WithIgnoreCleared();

            return true;
        }

        /// <remarks>Игнор бросившего искать существа снимает только удар, нанесённый уже после входа в нынешнее состояние.</remarks>
        private bool CanChooseAttacker(GameEntity mob, MobBehaviourDefinition behaviour, uint tick, MobAttackerMemory memory)
        {
            GameEntity attacker = LivingEntityFinder.Find(_game, memory.NetworkId);
            bool isAlive = MobTargetMemory.CanRemember(attacker, memory.LastHitTick);
            bool isFresh = tick - memory.Tick <= (uint)behaviour.ForgetTargetAfterTicks;
            bool isIgnored = IsIgnored(mob, memory.NetworkId, tick);
            bool hasNewHit = memory.LastHitTick > mob.mobBehaviourState.EnteredAtTick;
            bool isNoticeable = isIgnored == false || hasNewHit;

            return isAlive && isFresh && isNoticeable
                && IsHostile(mob, attacker, memory.IsProvoked)
                && MobChaseRange.IsWithinDistance(mob, attacker, behaviour);
        }

        /// <remarks>Оповещение сохраняет тик исходного взгляда: чтение соседями не продлевает память всей стаи.</remarks>
        private bool TryChoosePackAlert(GameEntity mob, MobBehaviourDefinition behaviour, uint tick, out MobTargetChoice choice)
        {
            choice = MobTargetChoice.Keep;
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
            GameEntity target = LivingEntityFinder.Find(_game, alert.NetworkId);
            bool isTargetAlive = MobTargetMemory.CanRemember(target, alert.SeenAtTick) && IsHostile(mob, target, alert.IsProvoked);
            bool isInChaseRange = MobChaseRange.IsWithinDistance(mob, target, behaviour);
            bool isClearedProvocation = alert.IsProvoked && mob.hasMobAttackers
                && alert.SeenAtTick <= mob.mobAttackers.ClearedAtTick;

            if (isFresh == false || isNewer == false || isIgnored || isTargetAlive == false || isInChaseRange == false || isClearedProvocation)
                return false;

            choice = MobTargetChoice.Remember(alert.NetworkId, alert.Position, alert.SeenAtTick, IsProvokedBy(mob, target));

            return true;
        }

        private MobTargetChoice ChooseFromOwnMemory(GameEntity mob, MobBehaviourDefinition behaviour, uint tick)
        {
            if (mob.hasMobTarget == false)
                return MobTargetChoice.Keep;

            MobTargetComponent target = mob.mobTarget;
            GameEntity hunted = LivingEntityFinder.Find(_game, target.NetworkId);
            uint ticksUnseen = tick - target.LastSeenTick;
            bool isForgotten = ticksUnseen > (uint)behaviour.ForgetTargetAfterTicks;
            bool isInChaseRange = MobChaseRange.IsWithinDistance(mob, hunted, behaviour);

            if (hunted == null || isForgotten || isInChaseRange == false || TeamRelation.AreEnemies(mob, hunted) == false)
                return MobTargetChoice.Forget;

            // Короткое чутьё: только что потерянного за углом врага существо ещё знает,
            // где он на самом деле. Срок забывания считается от взгляда, а не от чутья.
            bool isStillTracked = ticksUnseen <= (uint)behaviour.TrackLostTargetTicks && hunted.hasPosition;

            if (isStillTracked)
                return MobTargetChoice.Remember(target.NetworkId, hunted.position.Value, target.LastSeenTick, target.IsProvoked);

            return MobTargetChoice.Keep;
        }

        private static bool IsIgnored(GameEntity mob, uint networkId, uint tick)
        {
            return mob.hasMobIgnoredTarget && mob.mobIgnoredTarget.NetworkId == networkId
                && tick < mob.mobIgnoredTarget.UntilTick;
        }

        /// <remarks>
        /// Провокация: удар или оповещение стаи о нейтральном обидчике делает его врагом
        /// и без вражды фракций; союзника и себя — нет.
        /// </remarks>
        private static bool IsHostile(GameEntity mob, GameEntity other, bool isProvoked)
        {
            if (isProvoked)
                return TeamRelation.AreAllies(mob, other) == false;

            return TeamRelation.AreEnemies(mob, other);
        }

        /// <summary>Враг не по сторонам — значит, по провокации: память держит его, пока не забудет.</summary>
        private static bool IsProvokedBy(GameEntity mob, GameEntity enemy)
        {
            return TeamRelation.AreEnemiesBySide(mob, enemy) == false;
        }
    }
}
