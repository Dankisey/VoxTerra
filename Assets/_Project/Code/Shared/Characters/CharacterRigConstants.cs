namespace _Project.Code.Shared.Characters
{
    public sealed class CharacterRigConstants
    {
        public const float RIG_HEIGHT = 2.1875f;

        public const float SHAPE_HEIGHT = 2.125f;

        public float ScaleFor(float shapeHeight)
        {
            return shapeHeight / SHAPE_HEIGHT;
        }
    }
}
