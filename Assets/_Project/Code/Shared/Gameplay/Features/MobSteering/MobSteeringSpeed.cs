using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    /// <summary>Разгон, торможение и ограничение скорости при повороте.</summary>
    public sealed class MobSteeringSpeed
    {
        private const float FULL_SPEED_SHARE = 1f;

        /// <param name="maxShare">Предел доли сразу, без торможения разгоном: на крутом отрезке полёта вертикаль иначе не успеет.</param>
        public void Apply(in MobSteeringInput input, float3 heading, float wantedShare, float maxShare, ref MobSteeringResult result)
        {
            float speedChange = input.Species.Acceleration / math.max(input.MoveSpeed, math.EPSILON) * SimulationTime.TICK_DELTA;
            bool hasHeading = math.lengthsq(heading) > math.EPSILON;
            result.SpeedShare = hasHeading ? MovedTowards(result.SpeedShare, wantedShare, speedChange) : 0f;
            result.SpeedShare = math.min(result.SpeedShare, maxShare);
            bool hasSeparateLook = input.LooksWhileMoving && input.HasGoal;

            if (hasSeparateLook)
                result.SpeedShare = math.min(result.SpeedShare, input.GoalSpeedShare);

            float alignedShare = result.SpeedShare * AlignedShareOf(input, heading, input.Species.TurningSpeedShare);
            result.Direction = heading * alignedShare;
        }

        private float AlignedShareOf(in MobSteeringInput input, float3 heading, float turningShare)
        {
            if (math.lengthsq(heading) <= math.EPSILON)
                return 0f;

            bool looksWhileMoving = input.LooksWhileMoving;

            if (looksWhileMoving)
                return FULL_SPEED_SHARE;

            float3 forward = MobPathMath.Flat(math.mul(input.Rotation, math.forward()));
            float alignment = math.dot(math.normalizesafe(forward), heading);

            return math.max(alignment, turningShare);
        }

        private float MovedTowards(float current, float wanted, float maxChange)
        {
            return current + math.clamp(wanted - current, -maxChange, maxChange);
        }

    }
}
