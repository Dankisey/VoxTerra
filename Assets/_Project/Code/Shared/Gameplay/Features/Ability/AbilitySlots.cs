using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Три способности игрока в том порядке, в котором они лежат на кнопках.</summary>
    /// <remarks>
    /// Ссылки на definition, а не идентификаторы: и сервер, и предсказание владельца обязаны
    /// считать стоимость, кулдаун и фазы по одним и тем же числам, а каталог у них общий и
    /// сверен по хэшу. Пустой слот — это null, и он просто не запускается.
    /// </remarks>
    public readonly struct AbilitySlots
    {
        public const int CAPACITY = 3;

        public readonly AbilityDefinition First;
        public readonly AbilityDefinition Second;
        public readonly AbilityDefinition Third;

        public AbilitySlots(AbilityDefinition first, AbilityDefinition second, AbilityDefinition third)
        {
            First = first;
            Second = second;
            Third = third;
        }

        public AbilityDefinition At(int slot)
        {
            if (slot == 0)
                return First;

            if (slot == 1)
                return Second;

            return slot == 2 ? Third : null;
        }

        /// <summary>Собирает слоты по идентификаторам loadout из общего боевого каталога.</summary>
        public static AbilitySlots FromCatalog(CombatCatalogData definitions, ushort firstId, ushort secondId, ushort thirdId)
        {
            if (definitions == null)
                return default(AbilitySlots);

            return new AbilitySlots(
                definitions.AbilityById(firstId),
                definitions.AbilityById(secondId),
                definitions.AbilityById(thirdId));
        }
    }
}
