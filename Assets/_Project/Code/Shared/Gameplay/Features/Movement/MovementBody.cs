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
    }
}
