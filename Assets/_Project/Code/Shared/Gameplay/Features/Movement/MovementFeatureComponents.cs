using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>
    /// Форма персонажа для столкновений: вертикальная капсула радиусом <see cref="Radius"/>
    /// и высотой <see cref="Height"/>, стоящая основанием в <c>Position</c>.
    /// </summary>
    /// <remarks>
    /// Это данные, а не компонент Unity: <c>CapsuleCollider</c> в проекте не используется,
    /// потому что столкновения попадают в откатываемую симуляцию и считаются своей
    /// арифметикой (инвариант 8 в <c>CLAUDE.md</c>).
    ///
    /// <c>Position</c> персонажа — это ступни, поэтому капсула занимает по вертикали
    /// отрезок от <c>Position.y</c> до <c>Position.y + Height</c>.
    /// </remarks>
    [Game]
    public sealed class CapsuleShapeComponent : IComponent
    {
        public float Radius;
        public float Height;
    }
}
