using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Net;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Находит боевое действие, которое сейчас видно на персонаже.</summary>
    /// <remarks>
    /// Номер definition зрителю не едет — едут вид действия, номер в связке или слоте и оружие.
    /// Способность берётся из набора этого игрока: набор — его выбор, и выводить его из порядка
    /// каталога нельзя, иначе на чужом персонаже нарисовалась бы своя способность вместо применённой.
    /// </remarks>
    public static class VisibleActionDefinitionFinder
    {
        public static bool TryFind(
            CombatCatalog combat,
            ushort weaponId,
            in AbilitySlots abilities,
            in VisibleCombatAction action,
            out CombatActionDefinition definition
        )
        {
            CombatActionId kind = (CombatActionId)action.ActionId;

            definition = kind switch
            {
                CombatActionId.Ability => abilities.At(action.ComboIndex),

                CombatActionId.Katana => StrikeOf(combat, weaponId, action.ComboIndex),

                CombatActionId.Bow => ShotOf(combat, weaponId),

                _ => null
            };

            return definition != null;
        }

        private static CombatActionDefinition StrikeOf(CombatCatalog combat, ushort weaponId, int comboIndex)
        {
            MeleeWeaponDefinition weapon = combat == null ? null : combat.Definitions.MeleeWeaponById(weaponId);

            return weapon == null ? null : weapon.StrikeActionAt(comboIndex);
        }

        private static CombatActionDefinition ShotOf(CombatCatalog combat, ushort weaponId)
        {
            BowWeaponDefinition bow = combat == null ? null : combat.Definitions.BowWeaponById(weaponId);

            return bow == null ? null : bow.Shot;
        }
    }
}
