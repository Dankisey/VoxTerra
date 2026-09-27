using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Stats
{
    /// <summary>Единственное место, где спрашивают «помечена ли цель».</summary>
    /// <remarks>
    /// Метка — не отдельная механика, а чужой модификатор получаемого урона больше единицы:
    /// способность собрана обычным <c>ModifyStat</c>. Поэтому обводку зажжёт и любой будущий
    /// дебафф уязвимости. Модификатор от самой цели не считается — метку ставит кто-то другой.
    /// </remarks>
    public static class CombatMark
    {
        private const float NEUTRAL_MULTIPLIER = 1f;
        private const ushort NO_STAT_ID = 0;
        private const uint NOT_MARKED = 0u;
        private const uint NO_NETWORK_ID = 0u;

        /// <summary>До какого тика цель помечена. Ноль означает «не помечена».</summary>
        public static uint UntilTick(GameEntity entity)
        {
            bool canCarryMark = entity != null
                && entity.isEnabled
                && entity.hasCombatStats
                && entity.hasCombatStatModifiers;

            if (canCarryMark == false)
                return NOT_MARKED;

            ushort damageTakenId = entity.combatStats.Value.IdOf(CombatStatKind.DamageTaken);

            if (damageTakenId == NO_STAT_ID)
                return NOT_MARKED;

            uint ownNetworkId = entity.hasNetworkId ? entity.networkId.Value : NO_NETWORK_ID;
            CombatStatModifierBuffer modifiers = entity.combatStatModifiers.Value;
            uint markedUntilTick = NOT_MARKED;

            for (int index = 0; index < modifiers.Count; index++)
            {
                CombatStatModifierEntry modifier = modifiers.EntryAt(index);
                bool isForeignVulnerability = IsVulnerability(modifier, damageTakenId)
                    && modifier.SourceNetworkId != ownNetworkId;

                if (isForeignVulnerability && modifier.ExpiresAtTick > markedUntilTick)
                    markedUntilTick = modifier.ExpiresAtTick;
            }

            return markedUntilTick;
        }

        private static bool IsVulnerability(CombatStatModifierEntry modifier, ushort damageTakenId)
        {
            return modifier.StatId == damageTakenId && modifier.Multiply > NEUTRAL_MULTIPLIER;
        }
    }
}
