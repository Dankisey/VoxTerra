namespace _Project.Code.Client.Presentation.Characters.Hands
{
    public sealed class HandShapeMotion
    {
        public HandShapeBlend Left { get; } = new HandShapeBlend();

        public HandShapeBlend Right { get; } = new HandShapeBlend();

        public void Advance(HandShape left, HandShape right, float deltaTime, HandShapeSettings settings)
        {
            Left.Advance(left, deltaTime, settings);
            Right.Advance(right, deltaTime, settings);
        }
    }
}
