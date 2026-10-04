using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Что шаг движения меняет у одной сущности за тик; живёт только внутри вызова.</summary>
    public struct MovementState
    {
        /// <summary>Ступни, а не центр.</summary>
        public float3 Position;

        public float3 Velocity;

        public float3 Direction;

        public quaternion Rotation;

        /// <summary>Радианы без свёртки; <see cref="Rotation"/> выводится из него.</summary>
        public float Yaw;

        public bool IsGrounded;

        /// <summary>Тело плывёт после этого тика. Выводится из мира заново; для систем и зрителя, не для следующего тика.</summary>
        public bool IsSwimming;

        /// <summary>Куда тело всходит на ступень, единичный горизонтальный вектор; ноль — не всходит. См. <see cref="StepUpRules"/>.</summary>
        public float3 StepUpDirection;

        public bool IsJumpRequested;

        public bool IsSteppingUp => math.lengthsq(StepUpDirection) > 0f;
    }
}
