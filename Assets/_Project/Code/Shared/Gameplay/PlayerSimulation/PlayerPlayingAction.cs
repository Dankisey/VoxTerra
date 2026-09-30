using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Net;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    /// <summary>Какое боевое действие сейчас играет игрок, и какой кнопкой он им управляет.</summary>
    /// <remarks>
    /// Шаг владельца видит своё оружие и свои слоты, а не каталог, — по ним и ищется: удар связки
    /// по номеру в связке, выстрел — у лука, способность — по номеру слота. Рывок боевым действием
    /// не стал, и у него ответа нет.
    /// </remarks>
    public static class PlayerPlayingAction
    {
        public static CombatActionDefinition Of(
            CombatActionState action,
            MeleeWeaponDefinition katana,
            BowWeaponDefinition bow,
            AbilitySlots abilities
        )
        {
            switch ((CombatActionId)action.ActionId)
            {
                case CombatActionId.Katana:
                    return katana == null ? null : katana.StrikeActionAt(action.ComboIndex);

                case CombatActionId.Bow:
                    return bow == null ? null : bow.Shot;

                case CombatActionId.Ability:
                    return abilities.At(action.ComboIndex);

                default:
                    return null;
            }
        }

        /// <summary>Кнопка, которая начала это действие: её удержание и отпускание и читают правила.</summary>
        public static PlayerInputButtons ButtonOf(CombatActionState action)
        {
            switch ((CombatActionId)action.ActionId)
            {
                case CombatActionId.Katana:
                case CombatActionId.Bow:
                    return PlayerInputButtons.PrimaryAttack;

                case CombatActionId.Ability:
                    return AbilityButtonOf(action.ComboIndex);

                default:
                    return PlayerInputButtons.None;
            }
        }

        public static bool IsButtonHeld(InputCommand input, CombatActionState action)
        {
            PlayerInputButtons button = ButtonOf(action);

            return button != PlayerInputButtons.None && (input.HeldButtons & button) != PlayerInputButtons.None;
        }

        private static PlayerInputButtons AbilityButtonOf(int slot)
        {
            return slot switch
            {
                AbilityRules.FIRST_SLOT => PlayerInputButtons.AbilityOne,

                AbilityRules.SECOND_SLOT => PlayerInputButtons.AbilityTwo,

                AbilityRules.THIRD_SLOT => PlayerInputButtons.AbilityThree,

                _ => PlayerInputButtons.None
            };
        }
    }
}
