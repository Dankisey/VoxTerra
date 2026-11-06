using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class FootMotion
    {
        private const float PHASE_START = 0f;
        private const float PHASE_END = 1f;
        private const float FLAT = 0f;
        private const float HEEL_STRIKE_FROM_PHASE = 0.5f;
        private const float SHIN_TUCK_END_PHASE = 0.7f;
        private const float NO_ARC = 0f;

        private const float ALLOWED_PULL = 0.01f;
        private readonly FootGroundQuery _footGroundQuery;
        private readonly FootMotionMath _footMotionMath;
        private readonly FootReach _footReach;

        public FootMotion(FootGroundQuery footGroundQueryDependency, FootMotionMath footMotionMathDependency, FootReach footReachDependency)
        {
            _footGroundQuery = footGroundQueryDependency;
            _footMotionMath = footMotionMathDependency;
            _footReach = footReachDependency;
        }

        public void Plant(ref FootState foot, float3 point, float yaw)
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

        public void StartLanding(ref FootState foot, float3 home, float bodyYaw, float swingSeconds)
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

        public void StartReturnStep(ref FootState foot, float3 home, float bodyYaw, float swingSeconds, CharacterAnimationSettings settings)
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

        public void StartStep(ref FootState foot, float3 target, float targetYaw, float swingSeconds, float arcHeight)
        {
            BeginSwingFromRendered(ref foot);
            foot.IsLanding = false;
            foot.SwingTo = target;
            foot.SwingToYaw = targetYaw;
            foot.SwingSeconds = swingSeconds;
            foot.ArcHeight = arcHeight;
            foot.SwingProgress = PHASE_START;
            foot.Mode = FootMode.Stepping;
        }

        public void StartLedgeStep(ref FootState foot, float3 target, float targetYaw, float swingSeconds, CharacterAnimationSettings settings)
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

        public void Chase(ref FootState foot, float3 desired, float bodyYaw, float deltaTime, float timeConstant)
        {
            foot.Mode = FootMode.Chasing;
            foot.Rendered = _footMotionMath.SmoothedTowards(foot.Rendered, desired, deltaTime, timeConstant);
            foot.RenderedYaw = _footMotionMath.SmoothedAngleTowards(foot.RenderedYaw, bodyYaw, deltaTime, timeConstant);
            foot.Position = foot.Rendered;
            foot.Yaw = foot.RenderedYaw;
        }

        public void Advance(ref FootState foot, float deltaTime)
        {
            if (foot.Mode != FootMode.Stepping)
                return;

            foot.SwingProgress += deltaTime / math.max(foot.SwingSeconds, math.EPSILON);

            if (foot.SwingProgress < PHASE_END)
                return;

            Plant(ref foot, foot.SwingTo, foot.SwingToYaw);
        }

        public void Render(ref FootState foot)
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
                ? _footMotionMath.LedgeSwingPositionOf(foot.SwingFrom, foot.SwingTo, foot.SwingProgress, foot.ArcHeight)
                : _footMotionMath.SwingPositionOf(foot.SwingFrom, foot.SwingTo, foot.SwingProgress, foot.ArcHeight) + SwingBendAt(foot);
            foot.RenderedYaw = foot.SwingFromYaw + _footMotionMath.WrappedAngle(foot.SwingToYaw - foot.SwingFromYaw) * math.saturate(foot.SwingProgress);
        }

        public void ApplyPitch(ref FootState foot, in FootPitchFrame pitchFrame, float deltaTime, CharacterAnimationSettings settings)
        {
            LegAnimationSettings legs = settings.Legs;

            if (foot.Mode == FootMode.Stepping)
            {
                float phase = math.saturate(foot.SwingProgress);

                foot.Pitch = foot.IsLanding
                    ? math.lerp(foot.SwingFromPitch, FLAT, phase)
                    : SwingPitchOf(phase, pitchFrame.RunShare, legs);

                return;
            }

            float desired = foot.Mode == FootMode.Chasing ? math.radians(legs.AirToePitchDegrees) : HeelOffPitchOf(foot, pitchFrame, legs);
            foot.Pitch = _footMotionMath.SmoothedAngleTowards(foot.Pitch, desired, deltaTime, legs.PitchTimeConstant);
        }

        // Toe down after push-off; a walker lifts the toe before the heel strikes, a runner folds the shin up behind first.
        private float SwingPitchOf(float phase, float runShare, LegAnimationSettings legs)
        {
            float pushOff = math.radians(legs.PushOffPitchDegrees) * (PHASE_END - phase);
            float heelStrikeShare = math.saturate((phase - HEEL_STRIKE_FROM_PHASE) / (PHASE_END - HEEL_STRIKE_FROM_PHASE));
            float walking = pushOff - math.radians(legs.HeelStrikePitchDegrees) * heelStrikeShare;
            float tuckShare = math.sin(math.PI * math.saturate(phase / SHIN_TUCK_END_PHASE));
            float running = pushOff + math.radians(legs.RunShinTuckPitchDegrees) * tuckShare;

            return math.lerp(walking, running, runShare);
        }

        // A planted foot raises its heel as the hips pass ahead of it.
        private float HeelOffPitchOf(in FootState foot, in FootPitchFrame pitchFrame, LegAnimationSettings legs)
        {
            float3 offset = foot.Position - pitchFrame.Hip;
            float behind = -math.dot(new float3(offset.x, 0f, offset.z), pitchFrame.Forward);
            float fullRaiseDistance = math.max(pitchFrame.LegReach * legs.HeelOffReachShare, math.EPSILON);
            float raiseShare = math.saturate(behind / fullRaiseDistance);

            return math.radians(legs.HeelOffPitchDegrees) * raiseShare * raiseShare;
        }

        // Settle only the rendered height; moving the planted point would cause sliding.
        public void SettleOnGround(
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

            float ground = _footGroundQuery.SupportedGroundOf(world, root, foot.Position, isGrounded, settings) + body.AnkleHeight;
            float gap = ground - foot.Position.y;

            foot.SettleHeight = _footMotionMath.SmoothedScalar(foot.SettleHeight, gap, deltaTime, settings.Legs.GroundSettleTimeConstant);
            foot.Rendered.y = foot.Position.y + foot.SettleHeight;
        }

        public bool IsOutOfReach(in FootState foot, float3 hip, quaternion rotation, in CharacterProportions body)
        {
            float3 constrained = _footReach.ConstrainedToJoint(
                foot.Position,
                hip,
                rotation,
                body.LegReach,
                body.FootClearance,
                body.StanceHalfWidth
            );

            return math.distance(constrained, foot.Position) > ALLOWED_PULL;
        }

        public float PlantYawOf(float bodyYaw, float turnLead, CharacterAnimationSettings settings)
        {
            float limit = math.radians(settings.Legs.MaxFootYawOffsetDegrees);

            return bodyYaw + math.clamp(turnLead, -limit, limit);
        }

        // The bend fades in and out with the swing, so the foot still leaves and lands exactly on its points.
        private float3 SwingBendAt(in FootState foot)
        {
            float bendShare = math.sin(math.saturate(foot.SwingProgress) * math.PI);

            return foot.SwingBend * bendShare;
        }

        private void BeginSwingFromRendered(ref FootState foot)
        {
            foot.IsOverLedge = false;
            foot.SwingBend = float3.zero;
            foot.SwingFrom = foot.Rendered;
            foot.SwingFromYaw = foot.RenderedYaw;
            foot.SwingFromPitch = foot.Pitch;
        }
    }
}
