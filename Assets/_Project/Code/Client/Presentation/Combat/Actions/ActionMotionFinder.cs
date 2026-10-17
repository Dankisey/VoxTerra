using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Net.Bridges;

namespace _Project.Code.Client.Presentation.Combat.Actions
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
        private const int WINDUP_TRACK_PHASE = 0;
        private const int ACTIVE_TRACK_PHASE = 1;
        private const int RECOVERY_TRACK_PHASE = 2;
        private const int FINISH_TRACK_PHASE = 3;
        private const int DRAW_TRACK_PHASE = 0;
        private const int HOLD_TRACK_PHASE = 1;
        private const int RELEASE_TRACK_PHASE = 2;
        private const int BOW_RECOVERY_TRACK_PHASE = 3;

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

        /// <summary>Фаза дорожки удара для фазы действия: по одной на замах, активную, отход и фиксацию.</summary>
        /// <remarks>Неизвестная фаза считается фиксацией.</remarks>
        public static int StrikeTrackPhaseOf(CombatActionPhase phase)
        {
            switch (phase)
            {
                case CombatActionPhase.Windup:
                    return WINDUP_TRACK_PHASE;

                case CombatActionPhase.Active:
                    return ACTIVE_TRACK_PHASE;

                case CombatActionPhase.Recovery:
                    return RECOVERY_TRACK_PHASE;

                default:
                    return FINISH_TRACK_PHASE;
            }
        }

        /// <summary>Фаза дорожки лука для фазы выстрела: натяжение, удержание, выпуск, отход.</summary>
        /// <remarks>Неизвестная фаза считается отходом.</remarks>
        public static int BowTrackPhaseOf(CombatActionPhase phase)
        {
            switch (phase)
            {
                case CombatActionPhase.Draw:
                    return DRAW_TRACK_PHASE;

                case CombatActionPhase.Hold:
                    return HOLD_TRACK_PHASE;

                case CombatActionPhase.Release:
                    return RELEASE_TRACK_PHASE;

                default:
                    return BOW_RECOVERY_TRACK_PHASE;
            }
        }

        public static bool TryFindStrikeTrack(
            CombatCatalog combat,
            ActionPresentationCatalog presentation,
            ushort weaponId,
            in AbilitySlots abilities,
            in VisibleCombatAction action,
            out PoseTrack track,
            out int phaseDurationTicks
        )
        {
            track = null;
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

            track = strike.Track;
            phaseDurationTicks = ticks;

            return true;
        }

        /// <summary>Поза удара у атаки существа: определение по номеру, длина фазы — из определения.</summary>
        public static bool TryFindCreatureStrike(
            CombatCatalog combat,
            ActionPresentationCatalog presentation,
            ushort definitionId,
            out CombatActionDefinition definition,
            out StrikeAnimation strike
        )
        {
            definition = null;
            strike = null;

            if (combat == null || presentation == null)
                return false;

            definition = combat.Definitions.ActionById(definitionId);

            return definition != null && presentation.TryGetPose(definition, out strike);
        }

        public static bool TryFindCreatureStrikeTrack(
            CombatCatalog combat,
            ActionPresentationCatalog presentation,
            ushort definitionId,
            in VisibleCombatAction action,
            out PoseTrack track,
            out int phaseDurationTicks
        )
        {
            track = null;
            phaseDurationTicks = NO_TICKS;

            bool hasStrike = TryFindCreatureStrike(combat, presentation, definitionId, out CombatActionDefinition definition, out StrikeAnimation strike);

            if (hasStrike == false || strike.HasMotion == false)
                return false;

            int ticks = PhaseTicksOf(definition, (CombatActionPhase)action.PhaseIndex);

            if (ticks <= NO_TICKS)
                return false;

            track = strike.Track;
            phaseDurationTicks = ticks;

            return true;
        }

        /// <summary>Последняя фаза удара существа: без фиксации удар кончается отходом.</summary>
        public static CombatActionPhase CreatureFinalPhaseOf(CombatActionDefinition definition)
        {
            bool hasFinish = definition != null && definition.FinishTicks > NO_TICKS;

            return hasFinish ? CombatActionPhase.Finish : CombatActionPhase.Recovery;
        }

        /// <summary>Поза лука у атаки существа: определение по номеру, длина фазы — по её границам.</summary>
        /// <param name="action">Действие с фазами лука; другие фазы — не натяжение, позы нет.</param>
        public static bool TryFindCreatureBowTrack(
            CombatCatalog combat,
            ActionPresentationCatalog presentation,
            ushort definitionId,
            in VisibleCombatAction action,
            out PoseTrack track,
            out int phaseDurationTicks
        )
        {
            track = null;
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

            track = animation.Track;
            phaseDurationTicks = ticks;

            return true;
        }

        public static bool TryFindBowTrack(
            CombatCatalog combat,
            ActionPresentationCatalog presentation,
            ushort weaponId,
            in VisibleCombatAction action,
            out PoseTrack track,
            out int phaseDurationTicks
        )
        {
            track = null;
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

            track = animation.Track;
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
