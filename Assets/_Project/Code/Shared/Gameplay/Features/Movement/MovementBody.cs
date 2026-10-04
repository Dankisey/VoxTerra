namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>То, что шаг движения только читает: габариты и подвижность. Изменяемое — в <see cref="MovementState"/>.</summary>
    public struct MovementBody
    {
        /// <summary>Радиус капсулы и половина ширины коробки.</summary>
        public float Radius;

        public float Height;

        public float Speed;

        public float JumpSpeed;

        /// <summary>Наибольший уступ, на который тело всходит без прыжка, в метрах; ноль — не всходит.</summary>
        public float StepHeight;

        /// <summary>Скорость подъёма на такой уступ, м/с.</summary>
        public float StepSpeed;
    }
}
