using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.Melee
{
    /// <summary>Эту цель этот экземпляр удара уже задел.</summary>
    [Game]
    public sealed class MeleeHitRecordComponent : IComponent
    {
        public uint SourceNetworkId;
        public uint ActionInstanceId;
        public uint TargetNetworkId;
    }
}
