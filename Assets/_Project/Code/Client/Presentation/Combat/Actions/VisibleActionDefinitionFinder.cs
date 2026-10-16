using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Bridges;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Находит боевое действие, которое сейчас видно на персонаже.</summary>
    /// <remarks>
    /// Видимый снимок хранит вид действия и номер в связке или слоте; оружие передаёт вызывающий код.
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
            WeaponDefinition weapon = combat == null ? null : combat.Definitions.WeaponById(weaponId);
            CombatActionState state = new CombatActionState
            {
                ActionId = action.ActionId,
                ComboIndex = action.ComboIndex
            };
            definition = PlayerPlayingAction.Of(
                state,
                weapon as MeleeWeaponDefinition,
                weapon as BowWeaponDefinition,
                abilities
            );

            return definition != null;
        }
    }
}
