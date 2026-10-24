using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    public sealed class CleanseStatusesSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly CombatStatusWriter _combatStatusWriter;
        private readonly StatusCarrierFinder _statusCarrierFinder;
        private readonly TeamRelation _teamRelation;

        public CleanseStatusesSystem(Contexts contexts,
            CombatStatusWriter combatStatusWriterDependency,
            StatusCarrierFinder statusCarrierFinderDependency,
            TeamRelation teamRelationDependency
        )
            : base(contexts.game, GameMatcher.CleanseRequest)
        {
            _combatStatusWriter = combatStatusWriterDependency;
            _statusCarrierFinder = statusCarrierFinderDependency;
            _teamRelation = teamRelationDependency;
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            CleanseRequestComponent request = entity.cleanseRequest;
            GameEntity target = _statusCarrierFinder.Find(_game, request.TargetNetworkId);

            if (target == null)
                return;

            CombatStatusBuffer statuses = target.combatStatuses.Value;
            bool hasChanged = false;

            for (int index = statuses.Count - 1; index >= 0; index--)
            {
                CombatStatusEntry status = statuses.EntryAt(index);
                GameEntity source = _game.GetEntityWithNetworkId(status.SourceNetworkId);

                if (_teamRelation.AreAllies(target, source))
                    continue;

                statuses.RemoveAt(index);
                hasChanged = true;
            }

            if (hasChanged)
                _combatStatusWriter.Write(target, statuses);
        }
    }
}
