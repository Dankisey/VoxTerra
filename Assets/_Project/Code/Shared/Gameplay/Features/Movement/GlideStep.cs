using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Полёт раскрытого планера за тик: нос, крен, скорость вдоль пути и поворот.</summary>
    /// <remarks>
    /// Модель энергии, как у планера Cube World: пике разгоняет, подъём носа гасит скорость и поднимает тело,
    /// а ниже скорости сваливания нос опускается сам. Поверх пути тело снижается всегда, поэтому без потока
    /// планер только теряет высоту. Поворот координированный: крен поворачивает тем круче, чем медленнее планер,
    /// и стоит скорости — нос задирается, чтобы повернуть. Статика — общая чистая формула для шага владельца и сервера.
    /// </remarks>
    public static class GlideStep
    {
        /// <summary>Ниже этой скорости поворот не считается делением: медленный планер иначе крутился бы на месте.</summary>
        private const float SLOWEST_TURNING_SPEED = 0.1f;

        /// <summary>Раскрывает планер, сохраняя скорость тела: раскрытие в падении сразу даёт разгон пике.</summary>
        public static GlideState Opened(GlideState glide, float3 velocity, GlideSettings settings)
        {
            float horizontalSpeed = math.length(velocity.xz);
            float pathPitch = math.atan2(velocity.y, horizontalSpeed);
            float lowestPitch = math.min(settings.DivePitch, settings.StallPitch);

            glide.IsOpen = true;
            glide.IsStalled = false;
            glide.Lift = 0f;
            glide.Pitch = math.clamp(pathPitch, lowestPitch, settings.ClimbPitch);
            glide.Bank = 0f;
            glide.Speed = math.clamp(math.length(velocity), settings.OpeningSpeed, settings.MaxSpeed);

            return glide;
        }

        /// <param name="moveAxis">Оси движения: Y вперёд опускает нос, назад поднимает; X — крен вправо и влево.</param>
        public static GlideState Fly(GlideState glide, float2 moveAxis, GlideSettings settings)
        {
            glide.IsStalled = IsStalled(glide, settings);

            float wantedPitch = glide.IsStalled ? settings.StallPitch : WantedPitchOf(moveAxis.y, settings);
            float wantedBank = math.clamp(moveAxis.x, -1f, 1f) * settings.MaxBank;
            glide.Pitch = MovedToward(glide.Pitch, wantedPitch, settings.PitchRate * SimulationTime.TICK_DELTA);
            glide.Bank = MovedToward(glide.Bank, wantedBank, settings.BankRate * SimulationTime.TICK_DELTA);

            float pullAlongPath = -settings.PathGravity * math.sin(glide.Pitch);
            float drag = settings.Drag * (glide.Speed - settings.LevelSpeed);
            float bankShare = math.abs(glide.Bank) / settings.MaxBank;
            float turnDrag = settings.TurnDrag * bankShare * glide.Speed;
            float acceleration = pullAlongPath - drag - turnDrag;
            glide.Speed = math.clamp(glide.Speed + acceleration * SimulationTime.TICK_DELTA, 0f, settings.MaxSpeed);

            return glide;
        }

        /// <summary>Поток поднимает планер: подъём растёт к скорости потока, вне потока гаснет с тем же ускорением.</summary>
        public static GlideState WithWind(GlideState glide, bool isInUpdraft, GlideSettings settings)
        {
            float wantedLift = isInUpdraft ? settings.UpdraftRiseSpeed : 0f;
            glide.Lift = MovedToward(glide.Lift, wantedLift, settings.UpdraftAcceleration * SimulationTime.TICK_DELTA);

            return glide;
        }

        /// <summary>Насколько повернуть курс за тик, радианы; положительный — вправо.</summary>
        public static float TurnOf(GlideState glide, GlideSettings settings)
        {
            float speed = math.max(glide.Speed, SLOWEST_TURNING_SPEED);
            float turnRate = settings.PathGravity * math.tan(glide.Bank) / speed;
            float limitedRate = math.clamp(turnRate, -settings.MaxTurnRate, settings.MaxTurnRate);

            return limitedRate * SimulationTime.TICK_DELTA;
        }

        /// <summary>Скорость тела: вдоль пути по курсу и наклону, постоянное снижение и подъём потока.</summary>
        public static float3 VelocityOf(GlideState glide, float yaw, GlideSettings settings)
        {
            float3 path = PathDirectionOf(glide.Pitch, yaw);

            return path * glide.Speed + new float3(0f, glide.Lift - settings.SinkSpeed, 0f);
        }

        /// <summary>Скорость вдоль пути, оставшаяся после столкновения: стена гасит её, скольжение по ней — нет.</summary>
        public static float SpeedAfterHit(GlideState glide, float yaw, float3 velocityAfterHit)
        {
            float3 path = PathDirectionOf(glide.Pitch, yaw);
            float keptSpeed = math.dot(velocityAfterHit, path);

            return math.clamp(keptSpeed, 0f, glide.Speed);
        }

        private static bool IsStalled(GlideState glide, GlideSettings settings)
        {
            if (glide.IsStalled)
                return glide.Speed < settings.StallSpeed + settings.StallRecoveryMargin;

            return glide.Speed < settings.StallSpeed;
        }

        private static float WantedPitchOf(float forwardAxis, GlideSettings settings)
        {
            float axis = math.clamp(forwardAxis, -1f, 1f);

            if (axis > 0f)
                return math.lerp(settings.NeutralPitch, settings.DivePitch, axis);

            return math.lerp(settings.NeutralPitch, settings.ClimbPitch, -axis);
        }

        private static float3 PathDirectionOf(float pitch, float yaw)
        {
            float horizontal = math.cos(pitch);

            return new float3(math.sin(yaw) * horizontal, math.sin(pitch), math.cos(yaw) * horizontal);
        }

        private static float MovedToward(float value, float target, float maxStep)
        {
            return value + math.clamp(target - value, -maxStep, maxStep);
        }
    }
}
