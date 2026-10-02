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
            ActionPresentationCatalog presentation,
            ushort weaponId,
            in AbilitySlots abilities,
            in VisibleCombatAction action,
            out StrikeAnimation strike
        )
        {
            return TryFindStrikeOf(combat, presentation, weaponId, abilities, action, out CombatActionDefinition _, out strike);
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
            ActionPresentationCatalog presentation,
            ushort weaponId,
            in AbilitySlots abilities,
            in VisibleCombatAction action,
            out StrikeMotionData motion,
            out int phaseDurationTicks
        )
        {
            motion = null;
            phaseDurationTicks = NO_TICKS;

            bool hasStrike = TryFindStrikeOf(
                combat,
                presentation,
                weaponId,
                abilities,
                action,
                out CombatActionDefinition definition,
                out StrikeAnimation strike
            );

            if (hasStrike == false || strike.HasMotion == false)
                return false;

            int ticks = PhaseTicksOf(definition, (CombatActionPhase)action.PhaseIndex);

            if (ticks <= NO_TICKS)
                return false;

            motion = strike.Motion;
            phaseDurationTicks = ticks;

            return true;
        }

        public static bool TryFindBowMotion(
            CombatCatalog combat,
            ActionPresentationCatalog presentation,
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

        /// <summary>Длина фазы боевого действия в тиках. Неизвестная фаза считается фиксацией.</summary>
        /// <remarks>
        /// Способность и удар — одинаковые боевые действия; у способности просто нет фиксации.
        /// Тем же ответом пользуется укус существа: длины фаз принадлежат бою, а не рисунку.
        /// </remarks>
        public static int PhaseTicksOf(CombatActionDefinition combatAction, CombatActionPhase phase)
        {
            if (combatAction == null)
                return NO_TICKS;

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

        /// <remarks>Ответ есть только у ударов оружия и способностей: у выстрела из лука поза другого вида.</remarks>
        private static bool TryFindStrikeOf(
            CombatCatalog combat,
            ActionPresentationCatalog presentation,
            ushort weaponId,
            in AbilitySlots abilities,
            in VisibleCombatAction action,
            out CombatActionDefinition definition,
            out StrikeAnimation strike
        )
        {
            definition = null;
            strike = null;

            bool isStrikeOrAbility = action.ActionId == (ushort)CombatActionId.Katana
                || action.ActionId == (ushort)CombatActionId.Ability;

            if (presentation == null || isStrikeOrAbility == false)
                return false;

            bool hasDefinition = VisibleActionDefinitionFinder.TryFind(combat, weaponId, abilities, action, out definition);

            return hasDefinition && presentation.TryGetPose(definition, out strike);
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
