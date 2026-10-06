using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems
{
    /// <summary>Запоминает за существом, кто его ударил в этом тике: ударившего оно заметит и без взгляда.</summary>
    /// <remarks>
    /// Читает однотиковый <c>DamageApplied</c> на запросах урона: поведение стоит после здоровья, и очистка
    /// ещё не сняла их. Непрямой урон (ловушка, утопление) никого не выдаёт — ударившего нет; урон от союзника
    /// врагом его не делает. Существо, которое сейчас никого не замечает (по дороге домой), запомнит удар,
    /// но решение его не возьмёт.
    /// </remarks>
    public sealed class NoticeMobAttackersSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public NoticeMobAttackersSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageApplied))
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity damage)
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
