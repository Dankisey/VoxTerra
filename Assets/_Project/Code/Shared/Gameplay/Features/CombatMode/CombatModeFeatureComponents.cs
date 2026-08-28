using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.CombatMode
{
    /// <summary>Тик, с которого игрок снова выходит из боевого режима.</summary>
    /// <remarks>
    /// Ноль означает свободный режим. Значение принадлежит симуляции и поэтому входит в
    /// снимок предсказания, а не хранится в камере или сетевом объекте.
    /// </remarks>
    [Game]
    public sealed class CombatModeUntilTickComponent : IComponent
    {
        public uint Value;
    }
}
