using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    public sealed class CharacterProportionCalculator
    {
        public const float NO_ARM = 0f;
        public const float REACH_MARGIN = 0.95f;
        private readonly HumanRestSizeReader _humanRestSizeReader;
        public CharacterProportionCalculator(HumanRestSizeReader humanRestSizeReaderDependency)
        {
            _humanRestSizeReader = humanRestSizeReaderDependency;
        }

        public CharacterProportions Of(CreatureRigView rig, float scale, CharacterAnimationSettings settings)
        {
            HumanRestSizes rest = _humanRestSizeReader.Of(rig);
            float hipHeight = rest.HipsPosition.y * scale;
            float ankleHeight = rest.AnkleHeight * scale;
            float shoulderHeight = rest.ShoulderPosition.y * scale;
            float shoulderHalfWidth = math.abs(rest.ShoulderPosition.x) * scale;
            float armRestLength = rest.ArmLength * scale;
            // Rest heights already include armature scale; the normal-height ratio does not.
            return From(scale * rig.ArmatureScale, ankleHeight, hipHeight, shoulderHeight, shoulderHalfWidth, armRestLength, settings);
        }

        public CharacterProportions From(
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

        public CharacterProportions ForLegs(float scale, float ankleHeight, float hipHeight, CharacterAnimationSettings settings)
        {
            return this.From(scale, ankleHeight, hipHeight, NO_ARM, NO_ARM, NO_ARM, settings);
        }

        private float SidewaysLimitOf(float legReach, float legDrop, float wanted)
        {
            float horizontal = math.sqrt(math.max(legReach * legReach - legDrop * legDrop, 0f));
            return math.min(wanted, horizontal * REACH_MARGIN);
        }
    }
}
