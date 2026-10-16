using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    public static class CombatInvisibility
    {
        public static bool IsHidden(GameEntity entity, CombatCatalogData definitions, uint tick)
        {
            return tick < UntilTick(entity, definitions);
        }

        public static uint UntilTick(GameEntity entity, CombatCatalogData definitions)
        {
            return LastingEffectFinder.LatestEndOf<InvisibilityLastingEffectData>(entity, definitions);
        }

        public static void Reveal(GameEntity entity, CombatCatalogData definitions)
        {
            StatusRemover.RemoveCarrying<InvisibilityLastingEffectData>(entity, definitions);
        }
    }
}
