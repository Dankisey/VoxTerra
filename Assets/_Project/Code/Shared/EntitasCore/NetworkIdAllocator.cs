using _Project.Code.Shared.EntitasCore.Common;

namespace _Project.Code.Shared.EntitasCore
{
    /// <remarks>Вызывает только сервер.</remarks>
    public sealed class NetworkIdAllocator
    {
        /// <summary>Ноль зарезервирован под «идентификатор не назначен».</summary>
        private const uint FIRST_NETWORK_ID = 1;

        private readonly GameContext _game;

        public NetworkIdAllocator(Contexts contexts)
        {
            _game = contexts.game;
        }

        public uint Allocate()
        {
            uint networkId = _game.hasNextNetworkId ? _game.nextNetworkId.Value : FIRST_NETWORK_ID;
            _game.ReplaceNextNetworkId(networkId + 1);

            return networkId;
        }
    }
}
