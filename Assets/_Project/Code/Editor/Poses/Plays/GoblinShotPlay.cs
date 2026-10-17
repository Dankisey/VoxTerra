using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Editor.Poses.Plays
{
    /// <summary>Выстрел гоблина: его атака существа с замахом, активной фазой и отходом по тикам из каталога.</summary>
    public sealed class GoblinShotPlay : MobTrackPlay
    {
        public const ushort SHOT_ID = 302;

        private readonly ushort _definitionId;

        public GoblinShotPlay(string label, CombatCatalog combat, ushort definitionId) : base(label, MobStandBody.Goblin)
        {
            HasWeaponPose = true;
            _definitionId = definitionId;
            CombatActionDefinition shot = combat.Definitions.ActionById(definitionId);

            if (shot == null)
                return;

            AddPhase(CombatActionPhase.Windup, shot.WindupTicks);
            AddPhase(CombatActionPhase.Active, shot.ActiveTicks);
            AddPhase(CombatActionPhase.Recovery, shot.RecoveryTicks);
        }

        public override bool IsBow => true;

        public override int TrackPhaseOf(CombatActionPhase phase)
        {
            CombatActionState action = new CombatActionState { PhaseIndex = (byte)phase };
            CombatActionPhase shown = MobHumanoidPose.ActionInputOf(action, 0, isBow: true).VisiblePhase;

            return ActionMotionFinder.BowTrackPhaseOf(shown);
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
