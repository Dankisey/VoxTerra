using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    /// <summary>Снимает с цели статусы, наложенные не союзником.</summary>
    /// <remarks>
    /// Половина очистки: вторую — чужие модификаторы статов — снимает такая же система
    /// в фиче статов. Разделены они потому, что живут в разных наборах данных, а запрос
    /// у них общий и приходит от одного эффекта.
    ///
    /// Источник, которого уже нет в мире, считается чужим: его статус всё равно некому
    /// защищать, а оставить висеть навсегда хуже, чем снять лишнее.
    /// </remarks>
    public sealed class CleanseStatusesSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public CleanseStatusesSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.CleanseRequest)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            CleanseRequestComponent request = entity.cleanseRequest;

            if (request.TargetNetworkId == 0u)
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.hasCombatStatuses == false)
                return;

            CombatStatusBuffer statuses = target.combatStatuses.Value;
            bool hasChanged = false;

            for (int index = statuses.Count - 1; index >= 0; index--)
            {
                CombatStatusEntry status = statuses.EntryAt(index);
                GameEntity source = _game.GetEntityWithNetworkId(status.SourceNetworkId);

                if (TeamRelation.AreAllies(target, source))
                    continue;

                statuses.RemoveAt(index);
                hasChanged = true;
            }

            if (hasChanged)
                target.ReplaceCombatStatuses(statuses);
        }
    }
}
