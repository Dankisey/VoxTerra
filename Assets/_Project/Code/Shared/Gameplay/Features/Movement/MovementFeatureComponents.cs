using Entitas;
using Entitas.CodeGeneration.Attributes;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Вертикальная капсула, стоящая основанием в <c>Position</c> — в ступнях.</summary>
    [Game, Replicated]
    public sealed class CapsuleShapeComponent : IComponent
    {
        public float Radius;
        public float Height;
    }
}
