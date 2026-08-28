using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.Melee
{
    /// <summary>Память о цели, уже задетой конкретным экземпляром активного удара.</summary>
    [Game]
    public sealed class MeleeHitRecordComponent : IComponent
    {
        public uint SourceNetworkId;
        public uint ActionInstanceId;
        public uint TargetNetworkId;
    }
}
