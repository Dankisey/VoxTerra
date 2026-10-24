using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    public static class BowMotion
    {
        private const float LOOSE_STRING_LENGTH = 0.2f;

        private const float FULL_DRAW_LENGTH = 0.5f;

        private const float MIN_DIRECTION_LENGTH = 1e-8f;

        private static readonly float3 Ahead = new float3(0f, 0f, 1f);

        // Blend out the hand-to-hand direction near rest, where it is unstable.
        public static float3 AimDirection(in BowSample sample)
        {
            float3 up = sample.BowUp;
            float3 ahead = InPlane(Ahead, up);
            float3 pull = sample.BowHand - sample.StringHand;
            float3 toHand = InPlane(pull, up);

            if (math.lengthsq(toHand) < MIN_DIRECTION_LENGTH)
                return ahead;

            float turn = math.saturate((math.length(pull) - LOOSE_STRING_LENGTH) / (FULL_DRAW_LENGTH - LOOSE_STRING_LENGTH));

            return math.normalize(math.lerp(ahead, toHand, turn));
        }

        public static quaternion WeaponRotation(in BowSample sample)
        {
            float3 aim = AimDirection(sample);
            quaternion look = quaternion.LookRotationSafe(aim, sample.BowUp);

            return math.mul(quaternion.AxisAngle(aim, math.radians(sample.BowRoll)), look);
        }

        public static float BodyPenetration(in BowSample sample, float scale)
        {
            float bowHand = CharacterBodyVolume.Penetration(sample.BowHand, CharacterBodyVolume.HAND_MARGIN, scale);
            float stringHand = CharacterBodyVolume.Penetration(ArrowNock(sample), CharacterBodyVolume.HAND_MARGIN, scale);

            return math.max(bowHand, stringHand);
        }

        public static float DrawLength(in BowSample sample)
        {
            return math.distance(sample.BowHand, sample.StringHand);
        }

        public static float3 ArrowNock(in BowSample sample)
        {
            return sample.BowHand - AimDirection(sample) * DrawLength(sample);
        }

        private static float3 InPlane(float3 direction, float3 up)
        {
            float3 flattened = direction - up * math.dot(direction, up);

            return math.lengthsq(flattened) < MIN_DIRECTION_LENGTH ? Ahead : math.normalize(flattened);
        }
    }
}
