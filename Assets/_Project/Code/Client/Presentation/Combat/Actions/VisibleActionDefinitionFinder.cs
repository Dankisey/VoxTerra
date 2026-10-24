using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Bridges;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    public sealed class VisibleActionDefinitionFinder
    {
        private readonly PlayerPlayingAction _playerPlayingAction;

        public VisibleActionDefinitionFinder(PlayerPlayingAction playerPlayingActionDependency)
        {
            _playerPlayingAction = playerPlayingActionDependency;
        }

        public bool TryFind(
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
            definition = _playerPlayingAction.Of(
                state,
                weapon as MeleeWeaponDefinition,
                weapon as BowWeaponDefinition,
                abilities
            );

            return definition != null;
        }
    }
}
