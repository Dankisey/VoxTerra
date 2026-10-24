using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    internal sealed class ActionPoseTrackFinder
    {
        private readonly CombatCatalog _combatCatalog;
        private readonly ActionPresentationCatalog _presentationCatalog;

        public ActionPoseTrackFinder(CombatCatalog combatCatalog, ActionPresentationCatalog presentationCatalog)
        {
            _combatCatalog = combatCatalog;
            _presentationCatalog = presentationCatalog;
        }

        public CombatActionPhase FinalStrikePhaseOf(in HumanoidActionInput action)
        {
            bool isCreatureAttack = action.VisibleAction.ActionId == (ushort)CombatActionId.CreatureAttack;

            if (isCreatureAttack == false)
                return ActionPoseTiming.FinalPhaseOf(action.VisibleAction.ActionId);

            return ActionPoseTiming.CreatureFinalPhaseOf(_combatCatalog?.Definitions.ActionById(action.State.DefinitionId));
        }

        public bool TryFindStrikeTrack(in HumanoidActionInput action, out PoseTrack track, out int phaseDurationTicks)
        {
            bool isCreatureAttack = action.VisibleAction.ActionId == (ushort)CombatActionId.CreatureAttack;

            if (isCreatureAttack)
            {
                return ActionMotionFinder.TryFindCreatureStrikeTrack(
                    _combatCatalog,
                    _presentationCatalog,
                    action.State.DefinitionId,
                    action.VisibleAction,
                    out track,
                    out phaseDurationTicks
                );
            }

            return ActionMotionFinder.TryFindStrikeTrack(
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
                return ActionMotionFinder.TryFindCreatureBowTrack(
                    _combatCatalog,
                    _presentationCatalog,
                    action.State.DefinitionId,
                    action.VisibleAction,
                    out track,
                    out phaseDurationTicks
                );
            }

            return ActionMotionFinder.TryFindBowTrack(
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
