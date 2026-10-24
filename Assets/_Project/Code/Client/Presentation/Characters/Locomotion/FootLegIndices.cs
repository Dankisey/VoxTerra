namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal static class FootLegIndices
    {
        private const int LEFT = 0;

        private const int LEGS_PER_PAIR = 2;

        private const float LEFT_SIDE = -1f;

        private const float RIGHT_SIDE = 1f;

        public static int PairOf(int leg)
        {
            return leg / LEGS_PER_PAIR;
        }

        public static int PartnerOf(int leg)
        {
            return leg % LEGS_PER_PAIR == LEFT ? leg + 1 : leg - 1;
        }

        public static float SideSignOf(int leg)
        {
            return leg % LEGS_PER_PAIR == LEFT ? LEFT_SIDE : RIGHT_SIDE;
        }

        public static int FirstLegOf(int pair)
        {
            return pair * LEGS_PER_PAIR;
        }
    }
}
