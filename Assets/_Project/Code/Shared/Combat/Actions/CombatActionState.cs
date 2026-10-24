using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.Actions
{
    public struct CombatActionState
    {
        public ushort ActionId;

        public ushort DefinitionId;

        public byte PhaseIndex;

        public uint PhaseStartedAtTick;

        public uint PhaseEndsAtTick;

        public uint ActionStartedAtTick;

        public uint ReleasedAtTick;

        public uint ActionInstanceId;

        public byte ComboIndex;

        public float LockedYaw;

        public uint ClaimedTick;

        public ushort RequestId;

        public CombatActionState WithDefinitionId(ushort definitionId)
        {
            CombatActionState action = this;
            action.DefinitionId = definitionId;
            return action;
        }

        public CombatActionState WithComboIndex(byte comboIndex)
        {
            CombatActionState action = this;
            action.ComboIndex = comboIndex;
            return action;
        }

        public CombatActionState WithLockedYaw(float lockedYaw)
        {
            CombatActionState action = this;
            action.LockedYaw = lockedYaw;
            return action;
        }

        public CombatActionState WithRequestId(ushort requestId)
        {
            CombatActionState action = this;
            action.RequestId = requestId;
            return action;
        }
}
}
