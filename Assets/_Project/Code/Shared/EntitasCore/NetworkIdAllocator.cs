using _Project.Code.Shared.EntitasCore.Common;

namespace _Project.Code.Shared.EntitasCore
{
    /// <summary>
    /// Выдаёт стабильные идентификаторы сетевых сущностей.
    /// </summary>
    /// <remarks>
    /// Счётчик хранится в состоянии (<see cref="NextNetworkIdComponent"/>), а не в поле
    /// этого класса: сервисы игрового состояния не хранят, иначе после загрузки сохранения
    /// счётчик начал бы с нуля и выдал бы идентификаторы, уже занятые сущностями мира.
    /// В вехе M2 выдавать идентификаторы будет только сервер — сам аллокатор при этом
    /// не изменится, изменится место, где его вызывают.
    /// </remarks>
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
