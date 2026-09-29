using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Единственное место, где спрашивают «видно ли эту сущность».</summary>
    /// <remarks>
    /// Невидимость — статус с её длящимся эффектом. Невидимого не выбирает целью чужой ИИ; урон
    /// по нему проходит и снимает такие статусы целиком. ИИ, который появится, обязан звать
    /// <see cref="IsHidden"/> до выбора цели.
    /// </remarks>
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
