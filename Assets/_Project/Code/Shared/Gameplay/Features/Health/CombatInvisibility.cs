using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    public sealed class CombatInvisibility
    {
        private readonly LastingEffectFinder _lastingEffectFinder;
        private readonly StatusRemover _statusRemover;

        public CombatInvisibility(LastingEffectFinder lastingEffectFinderDependency, StatusRemover statusRemoverDependency)
        {
            _lastingEffectFinder = lastingEffectFinderDependency;
            _statusRemover = statusRemoverDependency;
        }

        public bool IsHidden(GameEntity entity, CombatCatalogData definitions, uint tick)
        {
            return tick < UntilTick(entity, definitions);
        }

        public uint UntilTick(GameEntity entity, CombatCatalogData definitions)
        {
            return _lastingEffectFinder.LatestEndOf<InvisibilityLastingEffectData>(entity, definitions);
        }

        public void Reveal(GameEntity entity, CombatCatalogData definitions)
        {
            _statusRemover.RemoveCarrying<InvisibilityLastingEffectData>(entity, definitions);
        }
    }
}
