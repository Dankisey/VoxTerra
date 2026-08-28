using _Project.Code.Shared.Combat;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    [Game]
    public sealed class AbilityLoadoutComponent : IComponent
    {
        public ushort AbilityOneId;
        public ushort AbilityTwoId;
        public ushort AbilityThreeId;
    }

    [Game]
    public sealed class AbilityResourceComponent : IComponent
    {
        public float Current;
        public float Max;
    }

    [Game]
    public sealed class AbilityCooldownsComponent : IComponent
    {
        public uint AbilityOneReadyAtTick;
        public uint AbilityTwoReadyAtTick;
        public uint AbilityThreeReadyAtTick;
    }

    /// <summary>Тик, до которого общий ресурс не восстанавливается после траты.</summary>
    [Game]
    public sealed class AbilityResourceRegenBlockedUntilTickComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class AbilityUsageRequestComponent : IComponent
    {
        public uint SourceNetworkId;
        public ushort AbilityId;
        public ushort RequestId;
        public uint Tick;
        public float Yaw;
        public float Pitch;
        public byte CombatZoom;
    }

    [Game]
    public sealed class AbilityUsageValidatedComponent : IComponent
    {
    }

    [Game]
    public sealed class AbilityTargetsComponent : IComponent
    {
        public AbilityTargetBuffer Value;
    }
}
