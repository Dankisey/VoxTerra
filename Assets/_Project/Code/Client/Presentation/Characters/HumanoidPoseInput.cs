using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Всё, что кадр позы берёт у симуляции и сети. Собирается один раз до постановки.</summary>
    /// <remarks>Исполнитель позы не знает, откуда пришли числа: персонаж читает их из сети, тест задаёт сам.</remarks>
    public struct HumanoidPoseInput
    {
        public HumanoidPoseClock Clock;
        public HumanoidActionInput Action;

        /// <summary>Сетевой корень, за которым сглаживание ведёт арматуру.</summary>
        public Vector3 RootPosition;

        public Quaternion RootRotation;
        public bool NeedsOwnSmoothing;

        /// <summary>Куда смотрит персонаж: курс и наклон в радианах.</summary>
        public float2 Look;

        /// <summary>Опора по мнению симуляции: щуп отображения находит землю задолго до касания.</summary>
        public bool IsGrounded;

        public bool IsSwimming;

        /// <summary>Ноль — не всходит. Симуляция держит всходящего не на земле, но это не полёт.</summary>
        public float3 StepUpDirection;

        public ClimbState Climb;
        public GlideState Glide;
        public MovementBody Shape;
        public bool IsStaggered;
        public bool IsDead;

        /// <summary>Пришли ли от сервера числа прицела. Без них лук смотрит по взгляду.</summary>
        public bool HasAim;

        public CombatAimParams Aim;

        /// <summary>Команда, по которой целится лук; зрителю её заменяет луч взгляда.</summary>
        public InputCommand AimCommand;

        public bool IsSteppingUp => math.lengthsq(StepUpDirection) > 0f;

        public bool IsAirborne => IsGrounded == false && IsSteppingUp == false;
    }
}
