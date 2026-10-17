using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Примитивы движения; полный порядок тика игрока принадлежит <see cref="PlayerSimulationStep"/>.</summary>
    public static class MovementStep
    {
        private const int AXIS_X = 0;
        private const int AXIS_Y = 1;
        private const int AXIS_Z = 2;
        private const int MIN_SUBSTEPS = 1;

        public static MovementState Execute(
            MovementState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings
        )
        {
            PlayerSimulationState playerState = new() { Movement = state };
            PlayerCombatContent combatContent = new PlayerCombatContent(DodgeDefinition.Default);

            return PlayerSimulationStep.Execute(playerState, input, body, world, settings, combatContent).Movement;
        }

        /// <remarks>
        /// Клиент присылает оси и угол, а не вектор: вектор был бы результатом, а не намерением.
        /// Длина ограничивается здесь же — клиент не источник истины.
        /// </remarks>
        public static float3 WorldDirectionOf(float2 moveAxis, float yaw)
        {
            return math.mul(quaternion.RotateY(yaw), ClampToUnitLength(moveAxis));
        }

        /// <summary>Вертикаль не трогается: ею распоряжаются прыжок и гравитация.</summary>
        public static float3 WithHorizontalSpeed(float3 velocity, float3 direction, float speed)
        {
            float3 horizontal = direction * speed;

            return new float3(horizontal.x, velocity.y, horizontal.z);
        }

        /// <remarks>
        /// Толчок копится и прибавляется каждый тик, иначе ввод перезаписал бы его за тик.
        /// Вертикаль отрабатывается один раз — иначе толчок становится двигателем и держит
        /// в воздухе. В воздухе горизонталь не гаснет — иначе скачок «вязнет».
        /// </remarks>
        public static float3 ImpulseKeptAfterTick(float3 impulse, bool isGrounded, MovementSettings settings)
        {
            float3 horizontal = new(impulse.x, 0f, impulse.z);

            return isGrounded ? horizontal * settings.KnockbackKeptPerTick : horizontal;
        }

        public static float3 WithJumpSpeed(float3 velocity, float jumpSpeed)
        {
            return new float3(velocity.x, jumpSpeed, velocity.z);
        }

        public static float3 Fall(float3 velocity, MovementSettings settings)
        {
            float acceleratedSpeed = velocity.y + settings.Gravity * SimulationTime.TICK_DELTA;
            float fallSpeed = math.max(acceleratedSpeed, settings.MaxFallSpeed);

            return new float3(velocity.x, fallSpeed, velocity.z);
        }

        /// <remarks>
        /// Подшаги обязательны: на терминальной скорости за тик пролетается больше блока, и без них
        /// персонаж проходит сквозь пол. Оси — по отдельности и строго Y, X, Z: порядок влияет
        /// на результат, а переигрывание тика обязано его повторить.
        /// </remarks>
        public static void MoveThroughVoxels(
            IWorld world,
            MovementSettings settings,
            float halfWidth,
            float height,
            ref float3 position,
            ref float3 velocity
        )
        {
            int substeps = SubstepCountOf(velocity, settings);

            for (int substep = 0; substep < substeps; substep++)
            {
                float3 stepDelta = velocity * (SimulationTime.TICK_DELTA / substeps);

                MoveAlongAxis(world, AXIS_Y, stepDelta.y, halfWidth, height, ref position, ref velocity);
                MoveAlongAxis(world, AXIS_X, stepDelta.x, halfWidth, height, ref position, ref velocity);
                MoveAlongAxis(world, AXIS_Z, stepDelta.z, halfWidth, height, ref position, ref velocity);
            }
        }

        public static bool HasMoveDirection(float3 direction)
        {
            return math.lengthsq(direction) >= MovementConstants.MIN_DIRECTION_LENGTH_SQUARED;
        }

        /// <summary>Доворот в сторону движения — у тех, у кого нет взгляда (мобы).</summary>
        public static quaternion TurnedTowards(quaternion rotation, float3 direction, MovementSettings settings)
        {
            quaternion target = quaternion.LookRotationSafe(direction, math.up());
            float step = math.saturate(settings.TurnToMovementRate * SimulationTime.TICK_DELTA);

            return math.slerp(rotation, target, step);
        }

        /// <summary>Доворот курса корпуса к взгляду. Углы в радианах и без свёртки в один оборот.</summary>
        /// <remarks>
        /// Без свёртки корпус идёт туда же, куда игрок повёл мышь, а не короткой дугой в обратную сторону.
        /// В движении корпус встаёт по взгляду сразу — иначе персонаж бежит боком к своему взгляду.
        /// Стоя работают мёртвая зона (без неё корпус семенит от дрожи мыши), предел за тик
        /// и догон, когда отставание больше полуоборота.
        /// </remarks>
        public static float TurnedTowardsLook(float bodyYaw, float lookYaw, bool isMoving, MovementSettings settings)
        {
            if (isMoving)
                return lookYaw;

            float difference = lookYaw - bodyYaw;
            float distance = math.abs(difference);
            float deadZone = math.radians(settings.StandingTurnDeadZoneDegrees);

            if (distance <= deadZone)
                return bodyYaw;

            float limit = math.radians(settings.StandingMaxTurnDegreesPerTick);
            bool isFarBehind = distance > math.PI;

            if (isFarBehind)
                limit = math.max(limit, distance * settings.StandingTurnCatchUpShare);

            return bodyYaw + math.clamp(difference, -limit, limit);
        }

        /// <summary>Поворот от <paramref name="from"/> к <paramref name="to"/> вокруг вертикали не больше чем на <paramref name="maxRadians"/>.</summary>
        public static quaternion TurnedAtMost(quaternion from, quaternion to, float maxRadians)
        {
            float fromYaw = YawOf(from);
            float difference = YawOf(to) - fromYaw;
            float shortestDifference = math.atan2(math.sin(difference), math.cos(difference));
            float step = math.clamp(shortestDifference, -maxRadians, maxRadians);

            return quaternion.RotateY(fromYaw + step);
        }

        public static float YawOf(quaternion rotation)
        {
            float3 forward = math.mul(rotation, math.forward());

            return math.atan2(forward.x, forward.z);
        }

        /// <remarks>Нормализация явно через sqrt: внутри math.normalize может оказаться неточный rsqrt.</remarks>
        private static float3 ClampToUnitLength(float2 moveAxis)
        {
            float3 direction = new(moveAxis.x, 0f, moveAxis.y);
            float lengthSquared = math.lengthsq(direction);

            if (lengthSquared <= 1f)
                return direction;

            return direction / math.sqrt(lengthSquared);
        }

        private static int SubstepCountOf(float3 velocity, MovementSettings settings)
        {
            float distance = math.length(velocity) * SimulationTime.TICK_DELTA;
            int substepsByDistance = (int)math.ceil(distance / settings.MaxSubstepDistance);

            return math.max(MIN_SUBSTEPS, substepsByDistance);
        }

        private static void MoveAlongAxis(
            IWorld world,
            int axis,
            float amount,
            float halfWidth,
            float height,
            ref float3 position,
            ref float3 velocity
        )
        {
            if (amount == 0f)
                return;

            float before = position[axis];
            position[axis] += amount;

            if (VoxelBox.IsBlocked(world, position, halfWidth, height, out int3 blockMin, out int3 blockMax) == false)
                return;

            float wanted = position[axis];
            float resolved = ResolvedCoordinateOf(axis, amount, halfWidth, height, blockMin, blockMax);
            // Исходно занятая форма не даёт столкновению вытолкнуть тело против шага к другой грани блока.
            position[axis] = math.clamp(resolved, math.min(before, wanted), math.max(before, wanted));
            velocity[axis] = 0f;
        }

        /// <summary>Координата, при которой коробка встаёт вплотную к грани мешающего блока.</summary>
        /// <remarks>Подшаг короче блока, поэтому мешающий блок всегда в крайнем по движению слое.</remarks>
        private static float ResolvedCoordinateOf(int axis, float amount, float halfWidth, float height, int3 blockMin, int3 blockMax)
        {
            bool isMovingForward = amount > 0f;

            if (axis == AXIS_Y)
                return isMovingForward ? blockMax.y - height : blockMin.y + 1;

            return isMovingForward ? blockMax[axis] - halfWidth : blockMin[axis] + 1 + halfWidth;
        }
    }
}
