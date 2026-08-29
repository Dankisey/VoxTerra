using System;
using _Project.Code.Server.Net;
using _Project.Code.Shared.Net;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using Zenject;

namespace _Project.Code.Server.Features.Combat
{
    /// <summary>
    /// Меняет команду и флаг PvP по отладочному запросу игрока.
    /// </summary>
    /// <remarks>
    /// Живёт на сервере, потому что решение о том, кто кому враг, принимает он: фильтр PvP
    /// пропускает урон только когда у обоих игроков флаг включён и команды разные. Разреши
    /// клиенту менять это у себя — и два игрока разошлись бы в том, идёт между ними бой
    /// или нет.
    ///
    /// Команд ровно две, и этого достаточно: две команды покрывают обе проверяемые
    /// ситуации — свои и чужие. Третья не добавила бы ни одного нового случая.
    ///
    /// Существует до полноценного выбора команды, которого в вехе M5 нет.
    /// </remarks>
    public sealed class CombatDebugAuthority : IInitializable, IDisposable
    {
        private const byte TEAM_COUNT = 2;

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly NetworkObjectRegistry _objects;

        public CombatDebugAuthority(NetworkManager network, Contexts contexts, NetworkObjectRegistry objects)
        {
            _network = network;
            _game = contexts.game;
            _objects = objects;
        }

        public void Initialize()
        {
            _network.ServerManager.RegisterBroadcast<CombatDebugRequestMessage>(OnRequested);
        }

        public void Dispose()
        {
            _network.ServerManager.UnregisterBroadcast<CombatDebugRequestMessage>(OnRequested);
        }

        private void OnRequested(NetworkConnection connection, CombatDebugRequestMessage message, Channel channel)
        {
            GameEntity entity = _game.GetEntityWithOwnerConnectionId(connection.ClientId);

            if (entity == null || entity.hasTeamId == false || entity.hasPvPEnabled == false)
                return;

            byte teamId = entity.teamId.Value;
            bool isPvPEnabled = entity.pvPEnabled.Value;

            if (message.Request == CombatDebugRequest.NextTeam)
                teamId = (byte)((teamId + 1) % TEAM_COUNT);
            else
                isPvPEnabled = isPvPEnabled == false;

            entity.ReplaceTeamId(teamId);
            entity.ReplacePvPEnabled(isPvPEnabled);

            if (_objects.TryGetBridge(entity.networkId.Value, out PlayerNetworkBridge bridge))
                bridge.WriteTeam(teamId, isPvPEnabled);
        }
    }
}
