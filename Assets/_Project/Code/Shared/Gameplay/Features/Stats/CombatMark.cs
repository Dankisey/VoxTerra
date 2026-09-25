using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Stats
{
    /// <summary>Единственное место, где спрашивают «помечена ли цель».</summary>
    /// <remarks>
    /// <b>Метка — это не отдельная механика, а чужой модификатор получаемого урона больше
    /// единицы.</b> Способность «метка» собрана обычным <c>ModifyStat</c> с длительностью,
    /// и заводить рядом с ним второе состояние «помечен» значило бы держать одно и то же
    /// в двух местах. Поэтому правило читает то, что уже лежит в статах.
    ///
    /// Из этого следует и обобщение: любой будущий дебафф, который увеличивает получаемый
    /// урон, зажжёт на цели ту же обводку. Это верно по смыслу — игрок видит «по этому бьют
    /// больнее», а не «на нём висит способность номер пять».
    ///
    /// Свой собственный бафф уязвимости (если такой появится) не считается: метку ставит
    /// кто-то другой, и модификатор от самой цели пропускается.
    /// </remarks>
    public static class CombatMark
    {
        private const float NEUTRAL_MULTIPLIER = 1f;

        /// <summary>До какого тика цель помечена. Ноль означает «не помечена».</summary>
        public static uint UntilTick(GameEntity entity)
        {
            if (entity == null || entity.isEnabled == false)
                return 0u;

            if (entity.hasCombatStats == false || entity.hasCombatStatModifiers == false)
                return 0u;

            ushort damageTakenId = entity.combatStats.Value.IdOf(CombatStatKind.DamageTaken);

            if (damageTakenId == 0)
                return 0u;

            uint until = 0u;
            CombatStatModifierBuffer modifiers = entity.combatStatModifiers.Value;
            uint ownNetworkId = entity.hasNetworkId ? entity.networkId.Value : 0u;

            for (int index = 0; index < modifiers.Count; index++)
            {
                CombatStatModifierEntry modifier = modifiers.EntryAt(index);

                if (modifier.StatId != damageTakenId || modifier.Multiply <= NEUTRAL_MULTIPLIER)
                    continue;

                if (modifier.SourceNetworkId == ownNetworkId)
                    continue;

                if (modifier.ExpiresAtTick > until)
                    until = modifier.ExpiresAtTick;
            }

            return until;
        }
    }
}
