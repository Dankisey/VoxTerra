using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Вертикальная капсула, стоящая основанием в <c>Position</c> — в ступнях.</summary>
    [Game]
    public sealed class CapsuleShapeComponent : IComponent
    {
        public float Radius;
        public float Height;
    }
}
