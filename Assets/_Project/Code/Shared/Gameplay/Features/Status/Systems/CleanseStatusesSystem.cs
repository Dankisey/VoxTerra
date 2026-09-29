using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    /// <summary>Снимает с цели статусы, наложенные не союзником.</summary>
    /// <remarks>
    /// Очистка целиком: модификаторы статов выводятся из статусов и уходят вместе с ними.
    /// Исчезнувший источник считается чужим: его статус некому защищать.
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
            GameEntity target = StatusCarrierFinder.Find(_game, request.TargetNetworkId);

            if (target == null)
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
                CombatStatusWriter.Write(target, statuses);
        }
    }
}
