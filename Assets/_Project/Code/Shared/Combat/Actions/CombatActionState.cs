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
    }
}
