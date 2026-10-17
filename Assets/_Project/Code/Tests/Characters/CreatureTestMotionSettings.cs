namespace _Project.Code.Tests.Characters
{
    /// <summary>Как тестовый водитель ведёт существо: повороты, торможение, уступы и высота полёта.</summary>
    /// <remarks>Числа — условия проверки походок, а не игровые скорости существ: те задаются у мобов.</remarks>
    public sealed class CreatureTestMotionSettings
    {
        /// <summary>Скорость поворота к цели, градусы в секунду.</summary>
        public float TurnDegreesPerSecond { get; } = 180f;

        /// <summary>Доля скорости, пока существо смотрит мимо цели: меньше — больше разворачивается на месте.</summary>
        public float TurningSpeedShare { get; } = 0.1f;

        public float CircleRadius { get; private set; } = 6f;

        /// <summary>Длина прямой туда и обратно, метры.</summary>
        public float LineLength { get; private set; } = 16f;

        /// <summary>На каком расстоянии от цели существо останавливается, метры.</summary>
        public float StopDistance { get; } = 2.5f;

        /// <summary>Насколько дальше остановки должна уйти цель, чтобы дошедшее существо тронулось снова, метры.</summary>
        public float RestartMargin { get; } = 0.75f;

        /// <summary>За сколько до остановки существо начинает тормозить, метры.</summary>
        public float ArrivalDistance { get; } = 2f;

        /// <summary>Разгон и торможение, м/с².</summary>
        public float Acceleration { get; } = 8f;

        /// <summary>Самый высокий уступ, на который существо всходит; выше — стена.</summary>
        public float MaxStepUp { get; } = 1.05f;

        /// <summary>Самый глубокий сход; глубже — обрыв.</summary>
        public float MaxStepDown { get; } = 3.05f;

        /// <summary>Как быстро тело следует за высотой земли, секунды; ноль — сразу.</summary>
        public float HeightTimeConstant { get; } = 0.08f;

        /// <summary>На какой высоте над землёй летящее держит ступни, метры.</summary>
        public float HoverHeight { get; } = 2.5f;

        /// <summary>Ниже этого над землёй прямо под собой летящее не опускается, метры.</summary>
        public float MinClearance { get; } = 1f;

        /// <summary>Как далеко вперёд летящее ищет подъём земли, метры.</summary>
        public float FlightLookAhead { get; } = 4f;

        /// <summary>Как быстро летящее следует за высотой полёта, секунды.</summary>
        public float ClimbTimeConstant { get; } = 0.3f;

        public CreatureTestMotionSettings WithCircleRadius(float radius)
        {
            CircleRadius = radius;

            return this;
        }

        public CreatureTestMotionSettings WithLineLength(float length)
        {
            LineLength = length;

            return this;
        }
    }
}
