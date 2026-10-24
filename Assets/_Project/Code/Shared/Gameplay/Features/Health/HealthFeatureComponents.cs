using _Project.Code.Shared.Combat.Effects;
using Entitas;
using Entitas.CodeGeneration.Attributes;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    [Game, Replicated]
    public sealed class HealthComponent : IComponent
    {
        public float Current;
        public float Max;
    }

    [Game, Replicated]
    public sealed class LastDamagedTickComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class DeathTickComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class RespawnAtTickComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class SpawnPositionComponent : IComponent
    {
        public Unity.Mathematics.float3 Value;
    }

    [Game, Replicated]
    public sealed class TeamIdComponent : IComponent
    {
        public byte Value;
    }

    [Game, Replicated]
    public sealed class PvPEnabledComponent : IComponent
    {
        public bool Value;
    }

    [Game]
    public sealed class ParryReplyRequestComponent : IComponent
    {
        public uint ParrierNetworkId;
        public uint AttackerNetworkId;
        public ushort EffectSetId;
    }

    [Game]
    public sealed class GliderHitReplyRequestComponent : IComponent
    {
        public uint PilotNetworkId;
        public uint AttackerNetworkId;
    }

    [Game, Replicated]
    public sealed class ParryCaughtAtTickComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class DamageParriedComponent : IComponent
    {
    }

    [Game, Replicated]
    public sealed class DeadComponent : IComponent
    {
    }

    [Game]
    public sealed class DamageRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public uint SourceNetworkId;
        public float Amount;

        public CombatSourceKind SourceKind;

        public ushort DefinitionId;
        public ushort EffectId;
        public ushort DamageTypeId;
        public uint OriginalTick;
        public uint EffectBatchId;

        public bool IsIndirect;
    }

    [Game]
    public sealed class DamageAtWeakSpotComponent : IComponent
    {
    }

    [Game]
    public sealed class DamageValidatedComponent : IComponent
    {
    }

    [Game]
    public sealed class DamagePvPAcceptedComponent : IComponent
    {
    }

    [Game]
    public sealed class DamageHistoricalStateValidatedComponent : IComponent
    {
    }

    [Game]
    public sealed class DamageAllowedComponent : IComponent
    {
    }

    [Game]
    public sealed class DamageAppliedComponent : IComponent
    {
        public float Amount;

        public float FullAmount;
    }

    [Game]
    public sealed class HealRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public uint SourceNetworkId;
        public float Amount;
        public HealAmountKind Kind;
    }
}
