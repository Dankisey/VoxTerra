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
}
