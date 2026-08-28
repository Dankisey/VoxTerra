using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Три идентификатора способностей игрока в порядке кнопок.</summary>
    /// <remarks>
    /// В M5 выбора способностей ещё нет, поэтому loadout один на всех и выводится из каталога:
    /// первые три definition в порядке списка. Каталог у сервера и клиента сверен хэшем, значит
    /// обе стороны получают одинаковый набор без единого пакета.
    /// </remarks>
    public readonly struct AbilityLoadout
    {
        public readonly ushort FirstId;
        public readonly ushort SecondId;
        public readonly ushort ThirdId;

        public AbilityLoadout(ushort firstId, ushort secondId, ushort thirdId)
        {
            FirstId = firstId;
            SecondId = secondId;
            ThirdId = thirdId;
        }

        public static AbilityLoadout FromCatalog(CombatCatalogData definitions)
        {
            if (definitions == null)
                return default(AbilityLoadout);

            return new AbilityLoadout(
                IdAt(definitions, 0),
                IdAt(definitions, 1),
                IdAt(definitions, 2));
        }

        private static ushort IdAt(CombatCatalogData definitions, int index)
        {
            if (index >= definitions.Abilities.Count)
                return 0;

            AbilityDefinition ability = definitions.Abilities[index];

            return ability == null ? (ushort)0 : ability.Id;
        }
    }
}
