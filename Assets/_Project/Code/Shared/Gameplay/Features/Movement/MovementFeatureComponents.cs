using Entitas;
using Entitas.CodeGeneration.Attributes;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Метры в секунду.</summary>
    [Game, Replicated]
    public sealed class VelocityComponent : IComponent
    {
        public float3 Value;
    }

    /// <summary>Желаемое направление движения в плоскости XZ, длина не больше единицы.</summary>
    [Game]
    public sealed class DirectionComponent : IComponent
    {
        public float3 Value;
    }

    [Game]
    public sealed class JumpSpeedComponent : IComponent
    {
        public float Value;
    }

    /// <summary>Вертикальная капсула, стоящая основанием в <c>Position</c> — в ступнях.</summary>
    [Game, Replicated]
    public sealed class CapsuleShapeComponent : IComponent
    {
        public float Radius;
        public float Height;
    }

    /// <summary>Мягкий радиус личной дистанции: тело старается разойтись с другими носителями.</summary>
    /// <remarks>Физическую капсулу не увеличивает; у моба задаётся видом при появлении.</remarks>
    [Game]
    public sealed class PersonalSpaceComponent : IComponent
    {
        public float Value;
    }

    /// <summary>Самая быстрая скорость поворота корпуса моба, радианы в секунду.</summary>
    /// <remarks>Нет компонента — корпус доворачивается без предела; у тяжёлого вида задаётся видом при появлении.</remarks>
    [Game]
    public sealed class TurnSpeedLimitComponent : IComponent
    {
        public float Value;
    }

    /// <remarks>При запрете движения подъём выключен; цель остаётся для возврата после прерывания.</remarks>
    [Game]
    public sealed class FlightComponent : IComponent
    {
        public float TargetHeight;
        public float VerticalSpeed;
        public float VerticalAcceleration;
    }

    /// <summary>Уступ, на который тело всходит само, без прыжка: предельная высота и скорость подъёма.</summary>
    /// <remarks>У мобов; числа игрока едут в его габаритах, <see cref="MovementBody"/>.</remarks>
    [Game]
    public sealed class StepUpComponent : IComponent
    {
        public float MaxHeight;
        public float Speed;
    }

    /// <summary>Тело всходит на ступень в этом направлении: начатый с земли подъём доводится до конца.</summary>
    /// <remarks>Зрителю — ради шагателя: без него подъём выглядел бы прыжком, а стопа не знала бы, где уступ.</remarks>
    [Game, Replicated]
    public sealed class SteppingUpComponent : IComponent
    {
        /// <summary>Горизонтальный вектор единичной длины к уступу.</summary>
        public float3 Direction;
    }

    [Game, Replicated]
    public sealed class ClimbComponent : IComponent
    {
        public ClimbState Value;
    }

    [Game, Replicated]
    public sealed class GlideComponent : IComponent
    {
        public GlideState Value;
    }

    [Game, Replicated]
    public sealed class GroundedComponent : IComponent
    {
    }

    /// <summary>Вид умеет плавать: в глубокой воде держится у поверхности, а не идёт по дну.</summary>
    /// <remarks>У мобов, из вида; игрок плавает всегда, его шаг флага не читает.</remarks>
    [Game]
    public sealed class SwimmerComponent : IComponent
    {
    }

    /// <summary>Тело плывёт: воды над ступнями больше доли его высоты. Выводится из мира после перемещения.</summary>
    [Game, Replicated]
    public sealed class SwimmingComponent : IComponent
    {
    }

    /// <summary>Снимается после попытки исполнения.</summary>
    [Game]
    public sealed class JumpSelfRequestComponent : IComponent
    {
    }
}
