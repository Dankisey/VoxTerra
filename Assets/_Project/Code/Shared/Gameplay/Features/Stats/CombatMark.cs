using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Stats
{
    /// <summary>Единственное место, где спрашивают «помечена ли цель».</summary>
    /// <remarks>
    /// Метка — не отдельная механика, а чужой статус, поднимающий получаемый урон: способность
    /// собрана обычным статусом с <c>ModifyStat</c>. Поэтому обводку зажжёт и любой будущий
    /// дебафф уязвимости. Статус от самой цели не считается — метку ставит кто-то другой.
    /// </remarks>
    public static class CombatMark
    {
        private const float NEUTRAL_MULTIPLIER = 1f;
        private const uint NOT_MARKED = 0u;
        private const uint NO_NETWORK_ID = 0u;

        /// <remarks>Статусы есть и у серверной сущности, и у зеркала клиента, поэтому вопрос один для обоих.</remarks>
        public static bool IsMarked(GameEntity entity, CombatCatalogData definitions, uint tick)
        {
            return tick < UntilTick(entity, definitions);
        }

        /// <summary>До какого тика цель помечена. Ноль означает «не помечена».</summary>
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
