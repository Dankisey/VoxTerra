using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Net;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Находит по видимому действию его процедурное движение и длину текущей фазы.</summary>
    /// <remarks>
    /// Длина фазы берётся из боевого каталога, а не из рисунка: тайминги принадлежат симуляции,
    /// а движение задано долями фазы.
    /// </remarks>
    public static class ActionMotionFinder
    {
        private const int BOW_HOLD_CYCLE_TICKS = 30;

        private const int NO_TICKS = 0;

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

        /// <remarks>Возврат в стойку начинается только с неё, иначе поза способности бросалась бы на одном кадре.</remarks>
        public static CombatActionPhase FinalPhaseOf(ushort actionId)
        {
            bool isAbility = actionId == (ushort)CombatActionId.Ability;

            return isAbility ? CombatActionPhase.Recovery : CombatActionPhase.Finish;
        }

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

        /// <summary>Поза лука у атаки существа: определение по номеру, длина фазы — по её границам.</summary>
        /// <param name="action">Действие с фазами лука; другие фазы — не натяжение, позы нет.</param>
        public static bool TryFindCreatureBowMotion(
            CombatCatalog combat,
            ActionPresentationCatalog presentation,
            ushort definitionId,
            in VisibleCombatAction action,
            out BowMotionData motion,
            out int phaseDurationTicks
        )
        {
            motion = null;
            phaseDurationTicks = NO_TICKS;

            CombatActionPhase phase = (CombatActionPhase)action.PhaseIndex;
            bool isBowPhase = phase == CombatActionPhase.Draw || phase == CombatActionPhase.Release || phase == CombatActionPhase.Recovery;
            bool isShown = combat != null && presentation != null && isBowPhase;

            if (isShown == false)
                return false;

            CombatActionDefinition definition = combat.Definitions.ActionById(definitionId);

            if (definition == null || presentation.TryGetPose(definition, out BowAnimation animation) == false || animation.HasMotion == false)
                return false;

            int ticks = (int)(action.PhaseEndsAtTick - action.PhaseStartedAtTick);

            if (ticks <= NO_TICKS)
                return false;

            motion = animation.Motion;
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

        /// <remarks>Своей длительности у удержания нет, это цикл дыхания.</remarks>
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
