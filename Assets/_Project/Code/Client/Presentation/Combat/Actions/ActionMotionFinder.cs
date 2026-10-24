using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Net.Bridges;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    public sealed class ActionMotionFinder
    {

        private const int NO_TICKS = 0;
        private readonly ActionPoseTiming _actionPoseTiming;
        private readonly VisibleActionDefinitionFinder _visibleActionDefinitionFinder;

        public ActionMotionFinder(
            ActionPoseTiming actionPoseTimingDependency,
            VisibleActionDefinitionFinder visibleActionDefinitionFinderDependency
        )
        {
            _actionPoseTiming = actionPoseTimingDependency;
            _visibleActionDefinitionFinder = visibleActionDefinitionFinderDependency;
        }

        public bool TryFindStrike(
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

        public bool TryFindStrikeTrack(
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

            int ticks = _actionPoseTiming.PhaseTicksOf(definition, (CombatActionPhase)action.PhaseIndex);

            if (ticks <= NO_TICKS)
                return false;

            track = strike.Track;
            phaseDurationTicks = ticks;

            return true;
        }

        public bool TryFindCreatureStrike(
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

        public bool TryFindCreatureStrikeTrack(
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

            int ticks = _actionPoseTiming.PhaseTicksOf(definition, (CombatActionPhase)action.PhaseIndex);

            if (ticks <= NO_TICKS)
                return false;

            track = strike.Track;
            phaseDurationTicks = ticks;

            return true;
        }

        public bool TryFindCreatureBowTrack(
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

        public bool TryFindBowTrack(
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

            int ticks = _actionPoseTiming.BowPhaseTicksOf(bow, (CombatActionPhase)action.PhaseIndex);

            if (ticks <= NO_TICKS)
                return false;

            track = animation.Track;
            phaseDurationTicks = ticks;

            return true;
        }

        private bool TryFindStrikeOf(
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

            bool hasDefinition = _visibleActionDefinitionFinder.TryFind(combat, weaponId, abilities, action, out definition);

            return hasDefinition && presentation.TryGetPose(definition, out strike);
        }
    }
}
