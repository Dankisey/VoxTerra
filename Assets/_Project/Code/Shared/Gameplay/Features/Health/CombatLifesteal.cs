using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Gameplay.Features.Status;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <remarks>Несколько статусов вампиризма не складываются: берётся самая большая доля.</remarks>
    public static class CombatLifesteal
    {
        private const float NO_LIFESTEAL = 0f;

        public static float FractionOf(GameEntity carrier, CombatCatalogData definitions)
        {
            if (LastingEffectFinder.CanCarryStatuses(carrier) == false || definitions == null)
                return NO_LIFESTEAL;

            CombatStatusBuffer statuses = carrier.combatStatuses.Value;
            float fraction = NO_LIFESTEAL;

            for (int index = 0; index < statuses.Count; index++)
            {
                StatusDefinition definition = definitions.StatusById(statuses.EntryAt(index).StatusId);

                if (definition == null || definition.TryGetLastingEffect(out LifestealLastingEffectData lifesteal) == false)
                    continue;

                fraction = math.max(fraction, lifesteal.Fraction);
            }

            return fraction;
        }
    }
}
