using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public static class FootMotionMath
    {
        private const float WHOLE = 1f;
        private const float FULL_TURN = 2f * math.PI;

        public static float3 SwingPositionOf(float3 from, float3 to, float phase, float arcHeight)
        {
            float clamped = math.saturate(phase);
            float3 position = math.lerp(from, to, clamped);

            position.y += math.sin(clamped * math.PI) * arcHeight;

            return position;
        }

        public static float3 LedgeSwingPositionOf(float3 from, float3 to, float phase, float clearance)
        {
            float3 over = new float3(from.x, math.max(from.y, to.y) + clearance, from.z);
            float rise = math.distance(from, over);
            float across = math.distance(over, to);
            float travelled = math.saturate(phase) * (rise + across);

            if (travelled <= rise && rise > math.EPSILON)
                return math.lerp(from, over, travelled / rise);

            float acrossShare = across > math.EPSILON ? (travelled - rise) / across : WHOLE;

            return math.lerp(over, to, math.saturate(acrossShare));
        }

        public static float3 SmoothedTowards(float3 current, float3 desired, float deltaTime, float timeConstant)
        {
            if (timeConstant <= math.EPSILON)
                return desired;

            float share = WHOLE - math.exp(-deltaTime / timeConstant);

            return math.lerp(current, desired, share);
        }

        public static float SmoothedScalar(float current, float desired, float deltaTime, float timeConstant)
        {
            if (timeConstant <= math.EPSILON)
                return desired;

            return math.lerp(current, desired, WHOLE - math.exp(-deltaTime / timeConstant));
        }

        public static float SmoothedAngleTowards(float current, float desired, float deltaTime, float timeConstant)
        {
            float difference = WrappedAngle(desired - current);

            if (timeConstant <= math.EPSILON)
                return current + difference;

            return current + difference * (WHOLE - math.exp(-deltaTime / timeConstant));
        }

        public static float WrappedAngle(float angle)
        {
            float wrapped = math.fmod(angle + math.PI, FULL_TURN);

            if (wrapped < 0f)
                wrapped += FULL_TURN;

            return wrapped - math.PI;
        }
    }
}
