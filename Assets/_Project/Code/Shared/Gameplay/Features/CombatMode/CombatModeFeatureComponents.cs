using Entitas;
using Entitas.CodeGeneration.Attributes;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.CombatMode
{
    /// <summary>Тик, с которого игрок снова выходит из боевого режима; ноль — свободный режим.</summary>
    /// <remarks>Принадлежит симуляции и входит в снимок предсказания, а не в камеру или сетевой объект.</remarks>
    [Game, Replicated]
    public sealed class CombatModeUntilTickComponent : IComponent
    {
        public uint Value;
    }
}
