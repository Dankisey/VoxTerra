namespace _Project.Code.Shared.Characters
{
    public sealed class CharacterRigConstants
    {
        public const float RIG_HEIGHT = 2f;

        public const float SHAPE_HEIGHT = 1.9375f;

        public float ScaleFor(float shapeHeight)
        {
            return shapeHeight / SHAPE_HEIGHT;
        }
    }
}
