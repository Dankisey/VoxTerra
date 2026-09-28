using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Как раскладываются стопы пары на этом шаге: обычный шаг, приставной боком или разнос по диагонали.</summary>
    /// <remarks>
    /// Решает вызывающий, а не цель шага: у двуногого разнос по диагонали — это бег вбок-вперёд на пределе вылета,
    /// а у вынесенного пояса четвероногого на пределе вылета идёт обычная рысь, и любая кривая включала бы
    /// разнос без границы по соседке.
    /// </remarks>
    public readonly struct StepLayout
    {
        private StepLayout(bool isSideways, bool isCappedDiagonal, bool isAtReachLimit)
        {
            IsSideways = isSideways;
            IsCappedDiagonal = isCappedDiagonal;
            IsAtReachLimit = isAtReachLimit;
        }

        /// <summary>Тело идёт больше поперёк курса, чем вдоль: приставной шаг.</summary>
        public bool IsSideways { get; }

        /// <summary>Шаг на пределе вылета по диагонали: стопы разносятся вдоль движения.</summary>
        public bool IsCappedDiagonal { get; }

        /// <summary>Длина шага упёрлась в вылет ноги: боковой шаг ставит отстающую стопу тоже широко.</summary>
        public bool IsAtReachLimit { get; }

        /// <summary>Держит ли стопа границу по соседке: у боковой и диагональной раскладок граница своя.</summary>
        public bool KeepsBesidePartner => IsSideways == false && IsCappedDiagonal == false;

        public static StepLayout Of(
            float3 velocity,
            quaternion rotation,
            in CharacterProportions body,
            float swingShare,
            CharacterAnimationSettings settings
        )
        {
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            bool isAtReachLimit = FootStepper.IsGaitAtReachLimit(speed, body, swingShare, settings);
            bool isCappedDiagonal = isAtReachLimit && FootStepper.IsDiagonalMovement(velocity, rotation);
            bool isSideways = FootStepper.IsSidewaysMovement(velocity, rotation);

            return new StepLayout(isSideways, isCappedDiagonal, isAtReachLimit);
        }

        public StepLayout WithoutDiagonalSplit()
        {
            return new StepLayout(IsSideways, false, IsAtReachLimit);
        }
    }
}
