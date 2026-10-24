using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    public readonly struct CharacterProportions
    {
        private const float NO_ARM = 0f;

        private const float REACH_MARGIN = 0.95f;

        public readonly float Scale;

        public readonly float AnkleHeight;

        public readonly float HipHeight;

        public readonly float ShoulderHeight;

        public readonly float ShoulderHalfWidth;

        public readonly float LegReach;

        public readonly float ArmReach;

        public readonly float HandClearance;

        public readonly float FootClearance;

        public readonly float StanceHalfWidth;

        public readonly float MinFootSeparation;
        public readonly float MaxFootSideways;

        public CharacterProportions(
            float scale,
            float ankleHeight,
            float hipHeight,
            float shoulderHeight,
            float shoulderHalfWidth,
            float legReach,
            float armReach,
            float handClearance,
            float footClearance,
            float stanceHalfWidth,
            float minFootSeparation,
            float maxFootSideways
        )
        {
            Scale = scale;
            AnkleHeight = ankleHeight;
            HipHeight = hipHeight;
            ShoulderHeight = shoulderHeight;
            ShoulderHalfWidth = shoulderHalfWidth;
            LegReach = legReach;
            ArmReach = armReach;
            HandClearance = handClearance;
            FootClearance = footClearance;
            StanceHalfWidth = stanceHalfWidth;
            MinFootSeparation = minFootSeparation;
            MaxFootSideways = maxFootSideways;
        }

        public float LegDrop => math.max(HipHeight - AnkleHeight, 0f);

        public static CharacterProportions Of(CreatureRigView rig, float scale, CharacterAnimationSettings settings)
        {
            HumanRestSizes rest = HumanRestSizes.Of(rig);
            float hipHeight = rest.HipsPosition.y * scale;
            float ankleHeight = rest.AnkleHeight * scale;
            float shoulderHeight = rest.ShoulderPosition.y * scale;
            float shoulderHalfWidth = math.abs(rest.ShoulderPosition.x) * scale;
            float armRestLength = rest.ArmLength * scale;

            // Rest heights already include armature scale; the normal-height ratio does not.
            return From(scale * rig.ArmatureScale, ankleHeight, hipHeight, shoulderHeight, shoulderHalfWidth, armRestLength, settings);
        }

        public static CharacterProportions From(
            float scale,
            float ankleHeight,
            float hipHeight,
            float shoulderHeight,
            float shoulderHalfWidth,
            float armRestLength,
            CharacterAnimationSettings settings
        )
        {
            LegAnimationSettings legs = settings.Legs;
            ArmAnimationSettings arms = settings.Arms;
            float legReach = hipHeight * legs.LegReachShare;
            float maxFootSideways = SidewaysLimitOf(legReach, hipHeight - ankleHeight, legs.MaxFootSideways * scale);

            return new CharacterProportions(
                scale,
                ankleHeight,
                hipHeight,
                shoulderHeight,
                shoulderHalfWidth,
                legReach,
                armRestLength * arms.ArmReachShare,
                arms.HandClearance * scale,
                hipHeight * legs.FootClearanceShare,
                legs.StanceHalfWidth * scale,
                legs.MinFootSeparation * scale,
                maxFootSideways
            );
        }

        public static CharacterProportions ForLegs(float scale, float ankleHeight, float hipHeight, CharacterAnimationSettings settings)
        {
            return From(scale, ankleHeight, hipHeight, NO_ARM, NO_ARM, NO_ARM, settings);
        }

        private static float SidewaysLimitOf(float legReach, float legDrop, float wanted)
        {
            float horizontal = math.sqrt(math.max(legReach * legReach - legDrop * legDrop, 0f));

            return math.min(wanted, horizontal * REACH_MARGIN);
        }
    }
}
