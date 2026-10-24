using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    public sealed class PackEntityFactory
    {
        private readonly GameContext _game;
        private readonly NetworkIdAllocator _ids;

        public PackEntityFactory(Contexts contexts, NetworkIdAllocator ids)
        {
            _game = contexts.game;
            _ids = ids;
        }

        public GameEntity Create()
        {
            GameEntity pack = _game.CreateEntity();
            pack.AddPackId(_ids.Allocate());

            return pack;
        }

        public GameEntity CreateFixed(int attackBudget)
        {
            GameEntity pack = Create();
            pack.AddFixedPack(attackBudget);

            return pack;
        }
    }
}
