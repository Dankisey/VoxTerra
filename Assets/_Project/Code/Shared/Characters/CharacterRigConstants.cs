namespace _Project.Code.Shared.Characters
{
    public static class CharacterRigConstants
    {
        public const float RIG_HEIGHT = 2f;

        public const float SHAPE_HEIGHT = 1.9375f;

        public static float ScaleFor(float shapeHeight)
        {
            return shapeHeight / SHAPE_HEIGHT;
        }
    }
}
