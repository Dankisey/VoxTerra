using _Project.Code.Shared.Combat;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Выстрел гоблина: его атака существа с замахом, активной фазой и отходом по тикам из каталога.</summary>
    public sealed class GoblinShotPlay : GoblinTrackPlay
    {
        private readonly ushort _definitionId;

        public GoblinShotPlay(string label, CombatCatalog combat, ushort definitionId) : base(label)
        {
            _definitionId = definitionId;
            CombatActionDefinition shot = combat.Definitions.ActionById(definitionId);

            if (shot == null)
                return;

            AddPhase(CombatActionPhase.Windup, shot.WindupTicks);
            AddPhase(CombatActionPhase.Active, shot.ActiveTicks);
            AddPhase(CombatActionPhase.Recovery, shot.RecoveryTicks);
        }

        protected override void WritePhase(in PosePhaseMark phase, uint startTick, ref GoblinPoseFrame frame)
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
