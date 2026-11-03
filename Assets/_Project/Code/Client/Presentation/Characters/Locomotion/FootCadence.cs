using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class FootCadence
    {
        private const float REACH_LIMIT_TOLERANCE = 0.999f;
        private const float STEPS_PER_PERIOD = 2f;
        private const float HALVES_PER_STEP = 2f;
        private const float HALF = 0.5f;
        private const float WHOLE = 1f;
        private const float TURNS_PER_ANGULAR_PERIOD = 2f;
        private const float GRAVITY = 9.81f;
        private readonly FootReach _footReach;

        public FootCadence(FootReach footReachDependency)
        {
            _footReach = footReachDependency;
        }

        public float StepPeriodOf(float speed, in CharacterProportions body, float swingShare, CharacterAnimationSettings settings)
        {
            LegAnimationSettings legs = settings.Legs;
            float fastest = STEPS_PER_PERIOD / math.max(legs.MaxStepsPerSecond, math.EPSILON);
            float slowest = STEPS_PER_PERIOD / math.max(legs.MinStepsPerSecond, math.EPSILON);

            if (speed <= math.EPSILON)
                return slowest;

            float usable = _footReach.UsableStepReachOf(_footReach.MaxStepReachOf(body), settings);
            float stance = HALVES_PER_STEP * PreferredHalfStepOf(speed, usable, body, legs) / speed;
            float longestSwing = legs.MaxSwingTicks * SimulationTime.TICK_DELTA;
            float shortestSwing = math.min(legs.MinSwingTicks * SimulationTime.TICK_DELTA, longestSwing);
            float unbounded = stance / math.max(WHOLE - swingShare, math.EPSILON);
            float swing = math.clamp(unbounded * swingShare, shortestSwing, longestSwing);

            return math.clamp(stance + swing, fastest, slowest);
        }

        public float GaitPeriodOf(
            float speed,
            float turnRate,
            in CharacterProportions body,
            float swingShare,
            CharacterAnimationSettings settings
        )
        {
            float linearPeriod = StepPeriodOf(speed, body, swingShare, settings);
            float angularSpeed = math.abs(turnRate);

            if (angularSpeed <= math.EPSILON)
                return linearPeriod;

            float fastest = STEPS_PER_PERIOD / math.max(settings.Legs.MaxStepsPerSecond, math.EPSILON);
            float angularPeriod = TURNS_PER_ANGULAR_PERIOD * math.radians(settings.Legs.MaxFootYawDrift) / angularSpeed;

            return math.max(math.min(linearPeriod, angularPeriod), fastest);
        }

        public float SwingSecondsOf(float speed, in CharacterProportions body, float swingShare, CharacterAnimationSettings settings)
        {
            float period = StepPeriodOf(speed, body, swingShare, settings);

            return SwingSecondsForPeriod(period, swingShare, settings);
        }

        public float SwingSecondsForPeriod(float period, float swingShare, CharacterAnimationSettings settings)
        {
            float slowest = settings.Legs.MaxSwingTicks * SimulationTime.TICK_DELTA;
            float fastest = settings.Legs.MinSwingTicks * SimulationTime.TICK_DELTA;

            return math.clamp(period * swingShare, math.min(fastest, slowest), slowest);
        }

        public float HalfStepLengthOf(float speed, in CharacterProportions body, float swingShare, CharacterAnimationSettings settings)
        {
            return HalfStepLengthOf(speed, _footReach.MaxStepReachOf(body), body, swingShare, settings);
        }

        public float HalfStepLengthOf(
            float speed,
            float maxReach,
            in CharacterProportions body,
            float swingShare,
            CharacterAnimationSettings settings
        )
        {
            float period = StepPeriodOf(speed, body, swingShare, settings);
            float stanceSeconds = math.max(period - SwingSecondsOf(speed, body, swingShare, settings), 0f);
            float usable = _footReach.UsableStepReachOf(maxReach, settings);

            return math.clamp(stanceSeconds * speed * HALF, math.min(settings.Legs.MinHalfStepLength, usable), usable);
        }

        public bool IsGaitAtReachLimit(
            float speed,
            in CharacterProportions body,
            float swingShare,
            CharacterAnimationSettings settings
        )
        {
            float usable = _footReach.UsableStepReachOf(_footReach.MaxStepReachOf(body), settings);

            return HalfStepLengthOf(speed, body, swingShare, settings) >= usable * REACH_LIMIT_TOLERANCE;
        }

        // Human step length grows with speed; matching it keeps short legs from mincing.
        private float PreferredHalfStepOf(float speed, float usable, in CharacterProportions body, LegAnimationSettings legs)
        {
            if (legs.RelativeStepLength <= 0f)
                return usable;

            float hipHeight = math.max(body.HipHeight, math.EPSILON);
            float froude = speed * speed / (GRAVITY * hipHeight);
            float stepLength = legs.RelativeStepLength * hipHeight * math.pow(froude, legs.StepLengthSpeedExponent);

            return math.clamp(stepLength * HALF, math.min(legs.MinHalfStepLength, usable), usable);
        }
    }
}
