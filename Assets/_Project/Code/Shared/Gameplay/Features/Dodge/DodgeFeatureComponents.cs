using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.Dodge
{
    /// <summary>Текущий запас стамины игрока.</summary>
    [Game]
    public sealed class StaminaComponent : IComponent
    {
        public float Value;
    }

    /// <summary>Тик, до которого стамина не регенерирует.</summary>
    [Game]
    public sealed class StaminaRegenBlockedUntilTickComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Первая граница тика без неуязвимости после рывка.</summary>
    [Game]
    public sealed class DodgeIFramesUntilTickComponent : IComponent
    {
        public uint Value;
    }
}
