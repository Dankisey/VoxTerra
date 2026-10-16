using _Project.Code.Shared.Combat.Effects;
using Entitas;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Status
{
    [Game, Replicated]
    public sealed class CombatStatusesComponent : IComponent
    {
        public CombatStatusBuffer Value;
    }

    [Game]
    public sealed class StatusApplyRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public uint SourceNetworkId;
        public ushort StatusId;
        public float Potency;
        public uint OriginalTick;
    }

    [Game]
    public sealed class StatusDispelRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public ushort StatusId;
    }
}
