using Entitas;

namespace _Project.Code.Client.Presentation.Characters
{
    public sealed class LocalPlayerEntity : IPlayerEntitySource
    {
        private readonly IGroup<GameEntity> _localPlayers;

        public LocalPlayerEntity(GameContext game)
        {
            _localPlayers = game.GetGroup(GameMatcher.LocalPlayer);
        }

        public GameEntity Entity => _localPlayers.GetSingleEntity();
    }
}
