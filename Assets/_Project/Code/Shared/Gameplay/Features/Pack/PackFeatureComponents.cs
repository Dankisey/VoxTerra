using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    [Game]
    public sealed class PackIdComponent : IComponent
    {
        [PrimaryEntityIndex] public uint Value;
    }

    [Game]
    public sealed class FixedPackComponent : IComponent
    {
        public int AttackBudget;
    }

    [Game]
    public sealed class PackLeaderComponent : IComponent
    {
    }

    [Game]
    public sealed class PackTargetComponent : IComponent
    {
        public uint NetworkId;
        public float3 Position;
        public uint SeenAtTick;
        public bool IsProvoked;
    }

    [Game]
    public sealed class MobPackChangedEventComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class PackAttackCursorComponent : IComponent
    {
        public uint Value;
        public uint PackId;
    }

    [Game]
    public sealed class PackAttackPermissionComponent : IComponent
    {
        public uint TargetNetworkId;
        public uint GrantedAtTick;
        public bool HasStarted;
    }
}
