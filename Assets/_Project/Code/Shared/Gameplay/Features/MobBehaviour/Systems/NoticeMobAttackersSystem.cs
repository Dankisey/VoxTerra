using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Gameplay.Features.Health;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems
{
    /// <summary>Ведёт всех нападавших до полного лечения и сигнал последнего удара для стаи.</summary>
    /// <remarks>
    /// Читает однотиковый <c>DamageApplied</c> на запросах урона: поведение стоит после здоровья, и очистка
    /// ещё не сняла их. Непрямой урон (ловушка, утопление) никого не выдаёт — ударившего нет; урон от союзника
    /// врагом его не делает. Нейтрал, попавший в существо, становится врагом — провокация (пользователь
    /// 2026-10-08), как случайная стрела в Minecraft. Существо, которое сейчас никого не замечает (по дороге
    /// домой), запомнит удар, но решение его не возьмёт.
    /// Владелец сначала очищает память прежней жизни, затем читает новые попадания в отдельном проходе.
    /// </remarks>
    public sealed class NoticeMobAttackersSystem : IExecuteSystem
    {
        private readonly List<GameEntity> _damageBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _memoryBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _historyBuffer = new List<GameEntity>();
        private readonly List<MobAttackerMemory> _attackerBuffer = new List<MobAttackerMemory>();
        private readonly GameContext _game;
        private readonly IGroup<GameEntity> _damages;
        private readonly IGroup<GameEntity> _memories;
        private readonly IGroup<GameEntity> _histories;

        public NoticeMobAttackersSystem(Contexts contexts)
        {
            _game = contexts.game;
            _damages = _game.GetGroup(GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageApplied));
            _memories = _game.GetGroup(GameMatcher.AllOf(GameMatcher.MobBehaviourState, GameMatcher.MobAttackedBy));
            _histories = _game.GetGroup(GameMatcher.AllOf(GameMatcher.MobBehaviourState, GameMatcher.MobAttackers));
        }

        public void Execute()
        {
            foreach (GameEntity mob in _histories.GetEntities(_historyBuffer))
                UpdateHistory(mob);

            foreach (GameEntity mob in _memories.GetEntities(_memoryBuffer))
            {
                MobAttackedByComponent memory = mob.mobAttackedBy;
                GameEntity attacker = _game.GetEntityWithNetworkId(memory.NetworkId);

                if (MobTargetMemory.CanRemember(attacker, memory.Tick) == false)
                    mob.RemoveMobAttackedBy();
            }

            foreach (GameEntity damage in _damages.GetEntities(_damageBuffer))
                Notice(damage);
        }

        private void UpdateHistory(GameEntity mob)
        {
            MobAttackersComponent history = mob.mobAttackers;
            bool isFullyHealed = mob.hasHealth && mob.health.Current >= mob.health.Max;
            bool mustClear = mob.isDead || isFullyHealed;

            if (mustClear)
            {
                if (history.Value.Length > 0)
                    mob.ReplaceMobAttackers(System.Array.Empty<MobAttackerMemory>(), (uint)_game.simulationTick.Value);

                if (mob.hasMobAttackedBy)
                    mob.RemoveMobAttackedBy();

                return;
            }

            _attackerBuffer.Clear();
            bool hasChanged = false;

            foreach (MobAttackerMemory entry in history.Value)
            {
                GameEntity attacker = _game.GetEntityWithNetworkId(entry.NetworkId);

                if (MobTargetMemory.CanRemember(attacker, entry.LastHitTick) == false)
                {
                    hasChanged = true;

                    continue;
                }

                MobAttackerMemory updated = entry;
                bool knowsTarget = mob.hasMobTarget && mob.mobTarget.NetworkId == entry.NetworkId
                    && mob.mobTarget.LastSeenTick >= entry.Tick;

                if (knowsTarget)
                {
                    updated.Position = mob.mobTarget.LastSeenPosition;
                    updated.Tick = mob.mobTarget.LastSeenTick;
                    hasChanged |= updated.Tick != entry.Tick || updated.Position.Equals(entry.Position) == false;
                }

                _attackerBuffer.Add(updated);
            }

            if (hasChanged)
                mob.ReplaceMobAttackers(_attackerBuffer.ToArray(), history.ClearedAtTick);
        }

        private void Notice(GameEntity damage)
        {
            DamageRequestComponent request = damage.damageRequest;

            if (request.IsIndirect)
                return;

            GameEntity mob = _game.GetEntityWithNetworkId(request.TargetNetworkId);
            GameEntity attacker = LivingEntityFinder.Find(_game, request.SourceNetworkId);
            bool canNotice = LivingEntityFinder.IsLiving(mob) && mob.hasMobBehaviourState
                && attacker != null && attacker.hasPosition;

            if (canNotice == false || TeamRelation.AreAllies(mob, attacker))
                return;

            uint tick = (uint)_game.simulationTick.Value;
            uint attackerId = attacker.networkId.Value;
            bool isProvoked = TeamRelation.AreEnemiesBySide(mob, attacker) == false;
            RememberAttack(mob, attacker, tick, isProvoked);

            // Двух ударивших в одном тике разводит номер, а не порядок запросов: решение должно повторяться.
            bool hasEarlierAttackerThisTick = mob.hasMobAttackedBy
                && mob.mobAttackedBy.Tick == tick
                && mob.mobAttackedBy.NetworkId <= attackerId;

            if (hasEarlierAttackerThisTick == false)
                mob.ReplaceMobAttackedBy(attackerId, attacker.position.Value, tick, isProvoked);
        }

        private void RememberAttack(GameEntity mob, GameEntity attacker, uint tick, bool isProvoked)
        {
            _attackerBuffer.Clear();
            uint clearedAtTick = mob.hasMobAttackers ? mob.mobAttackers.ClearedAtTick : 0u;

            if (mob.hasMobAttackers)
            {
                foreach (MobAttackerMemory entry in mob.mobAttackers.Value)
                {
                    if (entry.NetworkId != attacker.networkId.Value)
                        _attackerBuffer.Add(entry);
                }
            }

            _attackerBuffer.Add(new MobAttackerMemory
            {
                NetworkId = attacker.networkId.Value,
                Position = attacker.position.Value,
                Tick = tick,
                LastHitTick = tick,
                IsProvoked = isProvoked
            });
            _attackerBuffer.Sort((left, right) => left.NetworkId.CompareTo(right.NetworkId));
            mob.ReplaceMobAttackers(_attackerBuffer.ToArray(), clearedAtTick);
        }
    }
}
