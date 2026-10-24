using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    public sealed class BowMotion
    {
        private const float LOOSE_STRING_LENGTH = 0.2f;

        private const float FULL_DRAW_LENGTH = 0.5f;

        private const float MIN_DIRECTION_LENGTH = 1e-8f;

        private readonly float3 _ahead = new float3(0f, 0f, 1f);
        private readonly CharacterBodyVolume _characterBodyVolume;

        public BowMotion(CharacterBodyVolume characterBodyVolumeDependency)
        {
            _characterBodyVolume = characterBodyVolumeDependency;
        }

        // Blend out the hand-to-hand direction near rest, where it is unstable.
        public float3 AimDirection(in BowSample sample)
        {
            float3 up = sample.BowUp;
            float3 ahead = InPlane(_ahead, up);
            float3 pull = sample.BowHand - sample.StringHand;
            float3 toHand = InPlane(pull, up);

            if (math.lengthsq(toHand) < MIN_DIRECTION_LENGTH)
                return ahead;

            float turn = math.saturate((math.length(pull) - LOOSE_STRING_LENGTH) / (FULL_DRAW_LENGTH - LOOSE_STRING_LENGTH));

            return math.normalize(math.lerp(ahead, toHand, turn));
        }

        public quaternion WeaponRotation(in BowSample sample)
        {
            float3 aim = AimDirection(sample);
            quaternion look = quaternion.LookRotationSafe(aim, sample.BowUp);

            return math.mul(quaternion.AxisAngle(aim, math.radians(sample.BowRoll)), look);
        }

        public float BodyPenetration(in BowSample sample, float scale)
        {
            float bowHand = _characterBodyVolume.Penetration(sample.BowHand, CharacterBodyVolume.HAND_MARGIN, scale);
            float stringHand = _characterBodyVolume.Penetration(ArrowNock(sample), CharacterBodyVolume.HAND_MARGIN, scale);

            return math.max(bowHand, stringHand);
        }

        public float DrawLength(in BowSample sample)
        {
            return math.distance(sample.BowHand, sample.StringHand);
        }

        public float3 ArrowNock(in BowSample sample)
        {
            return sample.BowHand - AimDirection(sample) * DrawLength(sample);
        }

        private float3 InPlane(float3 direction, float3 up)
        {
            float3 flattened = direction - up * math.dot(direction, up);

            return math.lengthsq(flattened) < MIN_DIRECTION_LENGTH ? _ahead : math.normalize(flattened);
        }
    }
}
