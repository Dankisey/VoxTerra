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

    /// <summary>Высота, которую живое тело держит полётом, и пределы его вертикального движения.</summary>
    /// <remarks>При запрете движения подъём выключен; цель остаётся для возврата после прерывания.</remarks>
    [Game]
    public sealed class FlightComponent : IComponent
    {
        public float TargetHeight;
        public float VerticalSpeed;
        public float VerticalAcceleration;
    }

    /// <summary>Уступ, на который тело всходит само, без прыжка: предельная высота и скорость подъёма.</summary>
    /// <remarks>Только у мобов; игрок поднимается прыжком или подтягиванием.</remarks>
    [Game]
    public sealed class StepUpComponent : IComponent
    {
        public float MaxHeight;
        public float Speed;
    }

    /// <summary>Лазание и подтягивание игрока: идёт в предсказании и reconcile, зрителю — ради позы.</summary>
    [Game, Replicated]
    public sealed class ClimbComponent : IComponent
    {
        public ClimbState Value;
    }
}
