using _Project.Code.Client.Presentation.Characters;

namespace _Project.Code.Tests.Characters
{
    internal sealed class FixedPlayerEntity : IPlayerEntitySource
    {
        public FixedPlayerEntity(GameEntity entity)
        {
            Entity = entity;
        }

        public GameEntity Entity { get; }
    }
}
