using System;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Кто ищет путь: габариты тела, на что оно способно и что ему дорого.</summary>
    /// <remarks>Габариты те же, что у движения: путь проверяется теми же коробками, которыми тело потом пойдёт.</remarks>
    public struct PathAgent : IEquatable<PathAgent>
    {
        /// <summary>Ступни, недотянувшие до целой высоты на ошибку float, стоят на ней.</summary>
        private const float HEIGHT_TOLERANCE = 0.001f;

        /// <summary>Радиус капсулы и половина ширины коробки.</summary>
        public float Radius;

        public float Height;

        /// <summary>Наибольший уступ без прыжка, в блоках; совпадает со ступенью движения.</summary>
        public int StepBlocks;

        /// <summary>Самый глубокий сход с края, в блоках.</summary>
        public int FallBlocks;

        /// <summary>Самый длинный прыжок от клетки взлёта до клетки посадки, в блоках; меньше двух — не прыгает.</summary>
        public int JumpBlocks;

        /// <summary>Самая высокая стена, на которую тело вскарабкивается; не выше ступени — не лазает.</summary>
        public int ClimbBlocks;

        /// <summary>Самый высокий уступ, на который тело запрыгивает с места; не выше ступени — не запрыгивает.</summary>
        public int JumpUpBlocks;

        /// <summary>Плавает у поверхности глубокой воды; иначе вода выше головы для него закрыта.</summary>
        public bool CanSwim;

        public PathCosts Costs;

        /// <summary>Сколько блоков занимает тело поперёк.</summary>
        public int Width => math.max(1, (int)math.ceil(2f * (Radius - MovementConstants.COLLISION_EPSILON)));

        public bool CanJump => JumpBlocks >= 2;

        public bool CanClimb => ClimbBlocks > StepBlocks;

        public bool CanJumpUp => JumpUpBlocks > StepBlocks;

        /// <summary>Самый высокий подъём, доступный телу: ступенью, вскарабкиванием или прыжком.</summary>
        public int HighestRise => math.max(StepBlocks, math.max(CanClimb ? ClimbBlocks : 0, CanJumpUp ? JumpUpBlocks : 0));

        /// <summary>Те же габариты, способности и цены: путь одного годится другому.</summary>
        public bool Equals(PathAgent other)
        {
            return Radius == other.Radius
                && Height == other.Height
                && StepBlocks == other.StepBlocks
                && FallBlocks == other.FallBlocks
                && JumpBlocks == other.JumpBlocks
                && ClimbBlocks == other.ClimbBlocks
                && JumpUpBlocks == other.JumpUpBlocks
                && CanSwim == other.CanSwim
                && Costs.Equals(other.Costs);
        }

        /// <summary>Ступень движения в целых блоках: верх уступа всегда на целой высоте.</summary>
        public static int BlocksOf(float height)
        {
            return (int)math.floor(height + HEIGHT_TOLERANCE);
        }
    }
}
