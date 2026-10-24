using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    public sealed class ClimbPoseBones
    {
        public const int LEFT_HAND = 0;
        public const int RIGHT_HAND = 1;
        public const int LEFT_FOOT = 2;
        public const int RIGHT_FOOT = 3;

        private readonly CreatureBone[] _bones =
        {
            CreatureBone.LeftHand,
            CreatureBone.RightHand,
            CreatureBone.LeftFoot,
            CreatureBone.RightFoot
        };

        public CreatureBone BoneAt(int index)
        {
            return _bones[index];
        }
    }
}
