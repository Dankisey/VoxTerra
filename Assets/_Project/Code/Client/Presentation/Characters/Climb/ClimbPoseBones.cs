using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    /// <summary>Соответствие индексов памяти опор костям арматуры.</summary>
    internal static class ClimbPoseBones
    {
        public const int LEFT_HAND = 0;
        public const int RIGHT_HAND = 1;
        public const int LEFT_FOOT = 2;
        public const int RIGHT_FOOT = 3;

        private static readonly CreatureBone[] _bones =
        {
            CreatureBone.LeftHand,
            CreatureBone.RightHand,
            CreatureBone.LeftFoot,
            CreatureBone.RightFoot
        };

        public static CreatureBone BoneAt(int index)
        {
            return _bones[index];
        }
    }
}
