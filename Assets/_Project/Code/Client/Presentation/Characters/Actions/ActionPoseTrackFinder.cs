using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    internal sealed class ActionPoseTrackFinder
    {
        private readonly CombatCatalog _combatCatalog;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly ActionMotionFinder _actionMotionFinder;
        private readonly ActionPoseTiming _actionPoseTiming;

        public ActionPoseTrackFinder(CombatCatalog combatCatalog, ActionPresentationCatalog presentationCatalog,
            ActionMotionFinder actionMotionFinderDependency,
            ActionPoseTiming actionPoseTimingDependency
        )
        {
            _actionMotionFinder = actionMotionFinderDependency;
            _actionPoseTiming = actionPoseTimingDependency;
            _combatCatalog = combatCatalog;
            _presentationCatalog = presentationCatalog;
        }

        public CombatActionPhase FinalStrikePhaseOf(in HumanoidActionInput action)
        {
            bool isCreatureAttack = action.VisibleAction.ActionId == (ushort)CombatActionId.CreatureAttack;

            if (isCreatureAttack == false)
                return _actionPoseTiming.FinalPhaseOf(action.VisibleAction.ActionId);

            bool hasCatalog = _combatCatalog != null;
            CombatActionDefinition definition = hasCatalog ? _combatCatalog.Definitions.ActionById(action.State.DefinitionId) : null;

            return _actionPoseTiming.CreatureFinalPhaseOf(definition);
        }

        public bool TryFindStrikeTrack(in HumanoidActionInput action, out PoseTrack track, out int phaseDurationTicks)
        {
            bool isCreatureAttack = action.VisibleAction.ActionId == (ushort)CombatActionId.CreatureAttack;

            if (isCreatureAttack)
            {
                return _actionMotionFinder.TryFindCreatureStrikeTrack(
                    _combatCatalog,
                    _presentationCatalog,
                    action.State.DefinitionId,
                    action.VisibleAction,
                    out track,
                    out phaseDurationTicks
                );
            }

            return _actionMotionFinder.TryFindStrikeTrack(
                _combatCatalog,
                _presentationCatalog,
                action.EquippedWeaponId,
                action.Abilities,
                action.VisibleAction,
                out track,
                out phaseDurationTicks
            );
        }

        public bool TryFindBowTrack(in HumanoidActionInput action, out PoseTrack track, out int phaseDurationTicks)
        {
            bool isCreatureAttack = action.VisibleAction.ActionId == (ushort)CombatActionId.CreatureAttack;

            if (isCreatureAttack)
            {
                return _actionMotionFinder.TryFindCreatureBowTrack(
                    _combatCatalog,
                    _presentationCatalog,
                    action.State.DefinitionId,
                    action.VisibleAction,
                    out track,
                    out phaseDurationTicks
                );
            }

            return _actionMotionFinder.TryFindBowTrack(
                _combatCatalog,
                _presentationCatalog,
                action.EquippedWeaponId,
                action.VisibleAction,
                out track,
                out phaseDurationTicks
            );
        }
    }
}
