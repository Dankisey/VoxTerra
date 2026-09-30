using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Net;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Находит по видимому действию его процедурное движение и длину текущей фазы.</summary>
    /// <remarks>
    /// Длина фазы берётся из боевого каталога, а не из рисунка: тайминги принадлежат симуляции,
    /// а движение задано долями фазы и подстраивается само. Движения нет — обычный ответ <c>false</c>.
    /// </remarks>
    public static class ActionMotionFinder
    {
        /// <summary>Длина цикла дыхания на удержании лука: своей длительности у этой фазы нет.</summary>
        private const int BOW_HOLD_CYCLE_TICKS = 30;

        private const int NO_TICKS = 0;

        /// <summary>Анимация действия — для тех, кому нужны её признаки: вынимает ли удар клинок, двуручный ли хват.</summary>
        public static bool TryFindStrike(
            CombatCatalog combat,
            CombatAnimationCatalog presentation,
            ushort weaponId,
            in AbilitySlots abilities,
            in VisibleCombatAction action,
            out StrikeAnimation strike
        )
        {
            strike = null;

            if (presentation == null)
                return false;

            if (TryFindAbility(abilities, action, out AbilityDefinition ability))
                return presentation.TryGetAbility(ability, out strike);

            MeleeWeaponDefinition weapon = MeleeWeaponOf(combat, weaponId, action);

            return weapon != null && presentation.TryGetStrike(weapon, action.ComboIndex, out strike);
        }

        /// <summary>Фаза, в которой действие держит финальную позу: у ударов фиксация, у способностей отход.</summary>
        /// <remarks>Возврат в стойку начинается только с неё, иначе поза способности бросалась бы на одном кадре.</remarks>
        public static CombatActionPhase FinalPhaseOf(ushort actionId)
        {
            bool isAbility = actionId == (ushort)CombatActionId.Ability;

            return isAbility ? CombatActionPhase.Recovery : CombatActionPhase.Finish;
        }

        /// <remarks>Способности ведутся тем же движением, что и удары; отличается только то, откуда берутся тики.</remarks>
        public static bool TryFindMotion(
            CombatCatalog combat,
            CombatAnimationCatalog presentation,
            ushort weaponId,
            in AbilitySlots abilities,
            in VisibleCombatAction action,
            out StrikeMotionData motion,
            out int phaseDurationTicks
        )
        {
            motion = null;
            phaseDurationTicks = NO_TICKS;

            bool hasStrike = TryFindStrike(combat, presentation, weaponId, abilities, action, out StrikeAnimation strike);

            if (hasStrike == false || strike.HasMotion == false)
                return false;

            int ticks = StrikePhaseTicksOf(combat, weaponId, abilities, action);

            if (ticks <= NO_TICKS)
                return false;

            motion = strike.Motion;
            phaseDurationTicks = ticks;

            return true;
        }

        public static bool TryFindBowMotion(
            CombatCatalog combat,
            CombatAnimationCatalog presentation,
            ushort weaponId,
            in VisibleCombatAction action,
            out BowMotionData motion,
            out int phaseDurationTicks
        )
        {
            motion = null;
            phaseDurationTicks = NO_TICKS;

            bool isShot = combat != null && presentation != null && action.ActionId == (ushort)CombatActionId.Bow;

            if (isShot == false)
                return false;

            BowWeaponDefinition bow = combat.Definitions.BowWeaponById(weaponId);

            if (bow == null)
                return false;

            if (presentation.TryGetBow(bow, out BowAnimation animation) == false || animation.HasMotion == false)
                return false;

            int ticks = BowPhaseTicksOf(bow, (CombatActionPhase)action.PhaseIndex);

            if (ticks <= NO_TICKS)
                return false;

            motion = animation.Motion;
            phaseDurationTicks = ticks;

            return true;
        }

        /// <remarks>Способность и удар — одинаковые боевые действия; у способности просто нет фиксации.</remarks>
        private static int StrikePhaseTicksOf(
            CombatCatalog combat,
            ushort weaponId,
            in AbilitySlots abilities,
            in VisibleCombatAction action
        )
        {
            CombatActionPhase phase = (CombatActionPhase)action.PhaseIndex;

            if (TryFindAbility(abilities, action, out AbilityDefinition ability))
                return PhaseTicksOf(ability, phase);

            if (TryFindStrikeAction(combat, weaponId, action, out CombatActionDefinition strike))
                return PhaseTicksOf(strike, phase);

            return NO_TICKS;
        }

        /// <summary>Способность, которую играет действие, по номеру слота из набора этого игрока.</summary>
        /// <remarks>
        /// Набор — выбор игрока, и выводить его из порядка каталога нельзя: на чужом персонаже
        /// нарисовалась бы своя способность вместо применённой.
        /// </remarks>
        private static bool TryFindAbility(in AbilitySlots abilities, in VisibleCombatAction action, out AbilityDefinition ability)
        {
            ability = null;

            if (action.ActionId != (ushort)CombatActionId.Ability)
                return false;

            ability = abilities.At(action.ComboIndex);

            return ability != null;
        }

        private static MeleeWeaponDefinition MeleeWeaponOf(CombatCatalog combat, ushort weaponId, in VisibleCombatAction action)
        {
            bool isStrike = combat != null && action.ActionId == (ushort)CombatActionId.Katana;

            return isStrike ? combat.Definitions.MeleeWeaponById(weaponId) : null;
        }

        private static bool TryFindStrikeAction(
            CombatCatalog combat,
            ushort weaponId,
            in VisibleCombatAction action,
            out CombatActionDefinition strike
        )
        {
            MeleeWeaponDefinition weapon = MeleeWeaponOf(combat, weaponId, action);
            strike = weapon == null ? null : weapon.StrikeActionAt(action.ComboIndex);

            return strike != null;
        }

        private static int PhaseTicksOf(CombatActionDefinition combatAction, CombatActionPhase phase)
        {
            switch (phase)
            {
                case CombatActionPhase.Windup:
                    return combatAction.WindupTicks;

                case CombatActionPhase.Active:
                    return combatAction.ActiveTicks;

                case CombatActionPhase.Recovery:
                    return combatAction.RecoveryTicks;

                default:
                    return combatAction.FinishTicks;
            }
        }

        /// <remarks>
        /// Числа — из боевого действия выстрела: натяжение длится до полного заряда, выпуск — его
        /// активная фаза, отход — свой. Своей длительности у удержания нет, это цикл дыхания.
        /// </remarks>
        private static int BowPhaseTicksOf(BowWeaponDefinition bow, CombatActionPhase phase)
        {
            CombatActionDefinition shot = bow.Shot;

            if (shot == null)
                return NO_TICKS;

            switch (phase)
            {
                case CombatActionPhase.Draw:
                    ChargeHoldRuleData charge = ActionInputRules.ChargeOf(shot);

                    return charge == null ? NO_TICKS : charge.MaxChargeTicks;

                case CombatActionPhase.Hold:
                    return BOW_HOLD_CYCLE_TICKS;

                case CombatActionPhase.Release:
                    return shot.ActiveTicks;

                case CombatActionPhase.Recovery:
                    return shot.RecoveryTicks;

                default:
                    return NO_TICKS;
            }
        }
    }
}
