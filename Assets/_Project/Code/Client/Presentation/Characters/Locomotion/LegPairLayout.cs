using _Project.Code.Client.Presentation.Characters.Rig;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public readonly struct LegPairLayout
    {
        private const float NO_BODY_WIDTH = 0f;

        public readonly float ForwardOffset;

        public readonly CharacterProportions Body;

        public readonly float GroundFrom;

        public readonly float GroundTo;

        public readonly float GroundHalfWidth;

        public LegPairLayout(float forwardOffset, CharacterProportions body)
            : this(forwardOffset, body, forwardOffset, forwardOffset, NO_BODY_WIDTH)
        {
        }

        public LegPairLayout(float forwardOffset, CharacterProportions body, float groundFrom, float groundTo, float groundHalfWidth)
        {
            ForwardOffset = forwardOffset;
            Body = body;
            GroundFrom = groundFrom;
            GroundTo = groundTo;
            GroundHalfWidth = groundHalfWidth;
        }
    }
}
