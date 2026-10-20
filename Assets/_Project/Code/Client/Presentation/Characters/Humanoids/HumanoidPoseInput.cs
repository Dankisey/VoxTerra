using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    /// <summary>Всё, что кадр позы берёт у симуляции и сети. Собирается один раз до постановки.</summary>
    /// <remarks>Исполнитель позы не знает, откуда пришли числа: персонаж читает их из сети, тест задаёт сам.</remarks>
    public struct HumanoidPoseInput
    {
        public PoseClock Clock;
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

        /// <summary>Тело висит в чужой руке.</summary>
        public bool IsHeld;

        /// <summary>Тело летит, брошенное другим.</summary>
        public bool IsThrown;

        /// <summary>Куда тянется свободная кисть вместо своей дорожки: к телу, которое она хватает или поднимает.</summary>
        public HandReach FreeHandReach;

        public MovementBody Shape;
        public bool IsStaggered;
        public bool IsDead;

        /// <summary>Есть ли точка, в которую уйдёт выстрел из лука. Без неё лук смотрит по взгляду.</summary>
        public bool HasBowAim;

        /// <summary>Точка выстрела в мире: у игрока — из его команды, у существа — от сервера.</summary>
        public float3 BowAimPoint;

        /// <summary>Снаряд выстрела: от него зависит сторона лука, из которой выходит стрела.</summary>
        public ProjectileDefinition BowProjectile;

        public bool IsSteppingUp => math.lengthsq(StepUpDirection) > 0f;

        public bool IsAirborne => IsGrounded == false && IsSteppingUp == false;
    }
}
