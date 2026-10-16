using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    /// <remarks>
    /// Опорная стопа не двигается и не сглаживается — проскальзывание невозможно по построению. Переносимая в конце
    /// встаёт точно в цель.
    /// </remarks>
    public static class FootMotion
    {
        private const float PHASE_START = 0f;
        private const float PHASE_END = 1f;
        private const float FLAT = 0f;
        private const float NO_ARC = 0f;

        /// <summary>Сколько подтягивания отрисовки к пределу ноги ещё не повод шагать: на доли миллиметра тянет почти всегда.</summary>
        private const float ALLOWED_PULL = 0.01f;

        public static void Plant(ref FootState foot, float3 point, float yaw)
        {
            foot.Position = point;
            foot.Rendered = point;
            foot.Yaw = yaw;
            foot.RenderedYaw = yaw;
            foot.Mode = FootMode.Planted;
            foot.IsLanding = false;
            foot.IsOverLedge = false;
            foot.SecondsSinceStep = 0f;
            foot.SettleHeight = 0f;
        }

        /// <remarks>Переносом, а не догоном: он кончается точной постановкой. Без дуги — подъём по пути читался бы подскоком.</remarks>
        public static void StartLanding(ref FootState foot, float3 home, float bodyYaw, float swingSeconds)
        {
            BeginSwingFromRendered(ref foot);
            foot.SwingTo = home;
            foot.SwingToYaw = bodyYaw;
            foot.SwingSeconds = swingSeconds;
            foot.ArcHeight = NO_ARC;
            foot.SwingProgress = PHASE_START;
            foot.Mode = FootMode.Stepping;
            foot.IsLanding = true;
        }

        public static void StartReturnStep(ref FootState foot, float3 home, float bodyYaw, float swingSeconds, CharacterAnimationSettings settings)
        {
            BeginSwingFromRendered(ref foot);
            foot.SwingTo = home;
            foot.SwingToYaw = bodyYaw;
            foot.SwingSeconds = swingSeconds;
            foot.ArcHeight = settings.Legs.SwingArcHeight;
            foot.SwingProgress = PHASE_START;
            foot.Mode = FootMode.Stepping;
            foot.IsLanding = false;
        }

        public static void StartStep(ref FootState foot, float3 target, float targetYaw, float swingSeconds, CharacterAnimationSettings settings)
        {
            BeginSwingFromRendered(ref foot);
            foot.IsLanding = false;
            foot.SwingTo = target;
            foot.SwingToYaw = targetYaw;
            foot.SwingSeconds = swingSeconds;
            foot.ArcHeight = settings.Legs.SwingArcHeight;
            foot.SwingProgress = PHASE_START;
            foot.Mode = FootMode.Stepping;
        }

        /// <remarks>По прямой стопа прошла бы сквозь угол блока. Ниже таза её держит общее ограничение ноги.</remarks>
        public static void StartLedgeStep(ref FootState foot, float3 target, float targetYaw, float swingSeconds, CharacterAnimationSettings settings)
        {
            BeginSwingFromRendered(ref foot);
            foot.IsLanding = false;
            foot.IsOverLedge = true;
            foot.SwingTo = target;
            foot.SwingToYaw = targetYaw;
            foot.SwingSeconds = swingSeconds;
            foot.ArcHeight = settings.Legs.SwingArcHeight;
            foot.SwingProgress = PHASE_START;
            foot.Mode = FootMode.Stepping;
        }

        /// <summary>Сглаженно тянет стопу к желаемой точке, и её логическая точка едет вместе с отрисовкой.</summary>
        public static void Chase(ref FootState foot, float3 desired, float bodyYaw, float deltaTime, float timeConstant)
        {
            foot.Mode = FootMode.Chasing;
            foot.Rendered = FootStepper.SmoothedTowards(foot.Rendered, desired, deltaTime, timeConstant);
            foot.RenderedYaw = FootStepper.SmoothedAngleTowards(foot.RenderedYaw, bodyYaw, deltaTime, timeConstant);
            foot.Position = foot.Rendered;
            foot.Yaw = foot.RenderedYaw;
        }

        public static void Advance(ref FootState foot, float deltaTime)
        {
            if (foot.Mode != FootMode.Stepping)
                return;

            foot.SwingProgress += deltaTime / math.max(foot.SwingSeconds, math.EPSILON);

            if (foot.SwingProgress < PHASE_END)
                return;

            Plant(ref foot, foot.SwingTo, foot.SwingToYaw);
        }

        public static void Render(ref FootState foot)
        {
            if (foot.Mode != FootMode.Stepping)
            {
                bool isPlanted = foot.Mode == FootMode.Planted;
                float settleHeight = isPlanted ? foot.SettleHeight : 0f;

                foot.Rendered = foot.Position + new float3(0f, settleHeight, 0f);
                foot.RenderedYaw = foot.Yaw;

                return;
            }

            foot.Rendered = foot.IsOverLedge
                ? FootStepper.LedgeSwingPositionOf(foot.SwingFrom, foot.SwingTo, foot.SwingProgress, foot.ArcHeight)
                : FootStepper.SwingPositionOf(foot.SwingFrom, foot.SwingTo, foot.SwingProgress, foot.ArcHeight);
            foot.RenderedYaw = foot.SwingFromYaw + FootStepper.WrappedAngle(foot.SwingToYaw - foot.SwingFromYaw) * math.saturate(foot.SwingProgress);
        }

        /// <remarks>
        /// В переносе — напрямую: за несколько тиков переноса сглаживание не доходит до угла. Приземление разворачивает
        /// носок из воздушного угла в плоскую стопу одним движением, без угла отталкивания.
        /// </remarks>
        public static void ApplyPitch(ref FootState foot, float deltaTime, CharacterAnimationSettings settings)
        {
            if (foot.Mode == FootMode.Stepping)
            {
                float phase = math.saturate(foot.SwingProgress);

                foot.Pitch = foot.IsLanding
                    ? math.lerp(foot.SwingFromPitch, FLAT, phase)
                    : math.radians(settings.Legs.PushOffPitchDegrees) * (PHASE_END - phase);

                return;
            }

            float desired = foot.Mode == FootMode.Chasing ? math.radians(settings.Legs.AirToePitchDegrees) : FLAT;
            foot.Pitch = FootStepper.SmoothedAngleTowards(foot.Pitch, desired, deltaTime, settings.Legs.PitchTimeConstant);
        }

        /// <remarks>
        /// Правится только высота отрисовки, точка постановки не двигается — проскальзывания нет. Нужно потому,
        /// что точка ставится от сглаженного корня, который в момент касания ещё не осел.
        /// </remarks>
        public static void SettleOnGround(
            ref FootState foot,
            float3 root,
            bool isGrounded,
            float deltaTime,
            in CharacterProportions body,
            IWorld world,
            CharacterAnimationSettings settings
        )
        {
            if (foot.Mode != FootMode.Planted)
                return;

            float ground = FootStepper.SupportedGroundOf(world, root, foot.Position, isGrounded, settings) + body.AnkleHeight;
            float gap = ground - foot.Position.y;

            foot.SettleHeight = FootStepper.SmoothedScalar(foot.SettleHeight, gap, deltaTime, settings.Legs.GroundSettleTimeConstant);
            foot.Rendered.y = foot.Position.y + foot.SettleHeight;
        }

        /// <remarks>
        /// Меряется тем же ограничением, каким правится отрисовка, а не расстоянием до таза: сфера ещё цела,
        /// а поперечный вылет уже съел продольный запас, и стопу тянуло рывком.
        /// </remarks>
        public static bool IsOutOfReach(in FootState foot, float3 hip, quaternion rotation, in CharacterProportions body)
        {
            float3 constrained = FootStepper.ConstrainedToJoint(
                foot.Position,
                hip,
                rotation,
                body.LegReach,
                body.FootClearance,
                body.StanceHalfWidth
            );

            return math.distance(constrained, foot.Position) > ALLOWED_PULL;
        }

        public static float PlantYawOf(float bodyYaw, float turnRate, CharacterAnimationSettings settings)
        {
            float lead = turnRate * settings.Legs.FootTurnLeadSeconds;
            float limit = math.radians(settings.Legs.MaxFootYawOffsetDegrees);

            return bodyYaw + math.clamp(lead, -limit, limit);
        }

        private static void BeginSwingFromRendered(ref FootState foot)
        {
            foot.IsOverLedge = false;
            foot.SwingFrom = foot.Rendered;
            foot.SwingFromYaw = foot.RenderedYaw;
            foot.SwingFromPitch = foot.Pitch;
        }
    }
}
