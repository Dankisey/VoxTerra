using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Stats
{
    /// <remarks>
    /// Метка — не отдельная механика, а чужой статус, поднимающий получаемый урон, поэтому обводку зажжёт
    /// и любой дебафф уязвимости. Статус от самой цели не считается — метку ставит кто-то другой.
    /// </remarks>
    public static class CombatMark
    {
        private const float NEUTRAL_MULTIPLIER = 1f;
        private const uint NOT_MARKED = 0u;
        private const uint NO_NETWORK_ID = 0u;

        public static bool IsMarked(GameEntity entity, CombatCatalogData definitions, uint tick)
        {
            return tick < UntilTick(entity, definitions);
        }

        /// <summary>Ноль — не помечена.</summary>
        public static uint UntilTick(GameEntity entity, CombatCatalogData definitions)
        {
            if (LastingEffectFinder.CanCarryStatuses(entity) == false || definitions == null)
                return NOT_MARKED;

            uint ownNetworkId = entity.hasNetworkId ? entity.networkId.Value : NO_NETWORK_ID;
            CombatStatusBuffer statuses = entity.combatStatuses.Value;
            uint markedUntilTick = NOT_MARKED;

            for (int index = 0; index < statuses.Count; index++)
            {
                CombatStatusEntry status = statuses.EntryAt(index);
                StatusDefinition definition = definitions.StatusById(status.StatusId);
                bool isForeignVulnerability = status.SourceNetworkId != ownNetworkId
                    && IsVulnerability(definition, status.Stacks);

                if (isForeignVulnerability && status.ExpiresAtTick > markedUntilTick)
                    markedUntilTick = status.ExpiresAtTick;
            }

            return markedUntilTick;
        }

        private static bool IsVulnerability(StatusDefinition definition, int stacks)
        {
            if (definition == null)
                return false;

            foreach (LastingEffectData effect in definition.LastingEffects)
            {
                bool isDamageTakenModifier = effect is ModifyStatLastingEffectData modifier
                    && modifier.Stat != null
                    && modifier.Stat.Kind == CombatStatKind.DamageTaken
                    && LastingEffectStackScaler.MultiplierOf(modifier, stacks) > NEUTRAL_MULTIPLIER;

                if (isDamageTakenModifier)
                    return true;
            }

            return false;
        }
    }
}
