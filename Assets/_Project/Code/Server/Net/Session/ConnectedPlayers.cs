using System.Collections.Generic;

namespace _Project.Code.Server.Net.Session
{
    public sealed class ConnectedPlayers
    {
        private readonly Dictionary<int, ConnectedPlayer> _playersByClientId = new();

        public int Count => _playersByClientId.Count;

        public void Add(ConnectedPlayer player)
        {
            _playersByClientId.Add(player.ClientId, player);
        }

        public void Remove(int clientId)
        {
            _playersByClientId.Remove(clientId);
        }

        public bool TryGet(int clientId, out ConnectedPlayer player)
        {
            return _playersByClientId.TryGetValue(clientId, out player);
        }

        public bool IsOnline(string profileId)
        {
            foreach (ConnectedPlayer player in _playersByClientId.Values)
            {
                if (player.ProfileId == profileId)
                    return true;
            }

            return false;
        }
    }
}
