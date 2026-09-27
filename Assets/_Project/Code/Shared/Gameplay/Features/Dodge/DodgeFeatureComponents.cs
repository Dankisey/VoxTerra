using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.Dodge
{
    [Game]
    public sealed class StaminaComponent : IComponent
    {
        public float Value;
    }

    [Game]
    public sealed class StaminaRegenBlockedUntilTickComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Первый тик после рывка, в который неуязвимости уже нет.</summary>
    [Game]
    public sealed class DodgeIFramesUntilTickComponent : IComponent
    {
        public uint Value;
    }
}
