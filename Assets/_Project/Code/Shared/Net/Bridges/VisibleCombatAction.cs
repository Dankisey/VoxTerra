namespace _Project.Code.Shared.Net.Bridges
{
    public readonly struct VisibleCombatAction
    {
        public VisibleCombatAction(
            ushort actionId,
            byte comboIndex,
            uint instanceId,
            uint startedAtTick,
            bool hasStartedAtTick,
            byte phaseIndex = 0,
            uint phaseStartedAtTick = 0u,
            uint phaseEndsAtTick = 0u
        )
        {
            ActionId = actionId;
            ComboIndex = comboIndex;
            InstanceId = instanceId;
            StartedAtTick = startedAtTick;
            HasStartedAtTick = hasStartedAtTick;
            PhaseIndex = phaseIndex;
            PhaseStartedAtTick = phaseStartedAtTick;
            PhaseEndsAtTick = phaseEndsAtTick;
        }

        public ushort ActionId { get; }

        public byte ComboIndex { get; }

        public uint InstanceId { get; }

        public uint StartedAtTick { get; }

        public bool HasStartedAtTick { get; }

        public byte PhaseIndex { get; }

        public uint PhaseStartedAtTick { get; }

        public uint PhaseEndsAtTick { get; }
    }
}
