using Unity.Mathematics;

namespace _Project.Code.Shared.Net.Input
{
    public sealed class LookAngleLimiter
    {
        public const float MIN_PITCH_DEGREES = -75f;
        public const float MAX_PITCH_DEGREES = 80f;

        private const float FULL_TURN = 2f * math.PI;

        public float ClampPitch(float pitch)
        {
            return math.clamp(pitch, math.radians(MIN_PITCH_DEGREES), math.radians(MAX_PITCH_DEGREES));
        }

        // A yaw already inside one turn stays bit-identical, so an owner command wrapped once passes the server unchanged.
        public float WrapYaw(float yaw)
        {
            bool isWithinOneTurn = yaw >= -math.PI && yaw <= math.PI;

            if (isWithinOneTurn)
                return yaw;

            float wholeTurns = math.floor((yaw + math.PI) / FULL_TURN);

            return math.clamp(yaw - wholeTurns * FULL_TURN, -math.PI, math.PI);
        }
    }
}
