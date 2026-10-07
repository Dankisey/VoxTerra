using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Gameplay.Features.Health;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems
{
    /// <summary>Запоминает за существом, кто его ударил в этом тике: ударившего оно заметит и без взгляда.</summary>
    /// <remarks>
    /// Читает однотиковый <c>DamageApplied</c> на запросах урона: поведение стоит после здоровья, и очистка
    /// ещё не сняла их. Непрямой урон (ловушка, утопление) никого не выдаёт — ударившего нет; урон от союзника
    /// врагом его не делает. Существо, которое сейчас никого не замечает (по дороге домой), запомнит удар,
    /// но решение его не возьмёт.
    /// Владелец сначала очищает память прежней жизни, затем читает новые попадания в отдельном проходе.
    /// </remarks>
    public sealed class NoticeMobAttackersSystem : IExecuteSystem
    {
        private readonly List<GameEntity> _damageBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _memoryBuffer = new List<GameEntity>();
        private readonly GameContext _game;
        private readonly IGroup<GameEntity> _damages;
        private readonly IGroup<GameEntity> _memories;

        public NoticeMobAttackersSystem(Contexts contexts)
        {
            _game = contexts.game;
            _damages = _game.GetGroup(GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageApplied));
            _memories = _game.GetGroup(GameMatcher.AllOf(GameMatcher.MobBehaviourState, GameMatcher.MobAttackedBy));
        }

        public void Execute()
        {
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

        private void Notice(GameEntity damage)
        {
            DamageRequestComponent request = damage.damageRequest;

            if (request.IsIndirect)
                return;

            GameEntity mob = _game.GetEntityWithNetworkId(request.TargetNetworkId);
            GameEntity attacker = LivingEntityFinder.Find(_game, request.SourceNetworkId);
            bool canNotice = mob != null && mob.hasMobBehaviourState && attacker != null && attacker.hasPosition;

            if (canNotice == false || TeamRelation.AreEnemies(mob, attacker) == false)
                return;

            uint tick = (uint)_game.simulationTick.Value;
            uint attackerId = attacker.networkId.Value;

            // Двух ударивших в одном тике разводит номер, а не порядок запросов: решение должно повторяться.
            bool hasEarlierAttackerThisTick = mob.hasMobAttackedBy
                && mob.mobAttackedBy.Tick == tick
                && mob.mobAttackedBy.NetworkId <= attackerId;

            if (hasEarlierAttackerThisTick == false)
                mob.ReplaceMobAttackedBy(attackerId, attacker.position.Value, tick);
        }
    }
}
