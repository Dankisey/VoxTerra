using _Project.Code.Editor.Content;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;

namespace _Project.Code.Editor.Poses.Plays
{
    public sealed class TrollStrikePlay : MobTrackPlay
    {
        private readonly ushort _definitionId;
        private readonly ActionPoseTiming _actionPoseTiming = new ActionPoseTiming(
            actionInputRulesDependency: new ActionInputRules(
                actionInputRuleModulesDependency: new ActionInputRuleModules(combatActionPhaseReaderDependency: new CombatActionPhaseReader())
            )
        );
        public TrollStrikePlay(string label, CombatCatalog combat, ushort definitionId) : base(label, new AuthoringComposition().Get<MobStandBodies>().Troll)
        {
            HasWeaponPose = true;
            _definitionId = definitionId;
            CombatActionDefinition strike = combat.Definitions.ActionById(definitionId);

            if (strike == null)
                return;

            AddPhase(CombatActionPhase.Windup, strike.WindupTicks);
            AddPhase(CombatActionPhase.Active, strike.ActiveTicks);
            AddPhase(CombatActionPhase.Recovery, strike.RecoveryTicks);

            if (strike.FinishTicks > 0)
                AddPhase(CombatActionPhase.Finish, strike.FinishTicks);
        }

        public override int TrackPhaseOf(CombatActionPhase phase)
        {
            return _actionPoseTiming.StrikeTrackPhaseOf(phase);
        }

        protected override void WritePhase(in PosePhaseMark phase, uint startTick, ref MobStandFrame frame)
        {
            frame.Action = new CombatActionState
            {
                ActionId = (ushort)CombatActionId.CreatureAttack,
                DefinitionId = _definitionId,
                PhaseIndex = (byte)phase.Phase,
                PhaseStartedAtTick = startTick + (uint)phase.StartTick,
                PhaseEndsAtTick = startTick + (uint)phase.EndTick,
                ActionStartedAtTick = startTick,
                ActionInstanceId = startTick
            };
        }
    }
}
