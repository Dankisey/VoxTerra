namespace _Project.Code.Server.Net.Session
{
    public readonly struct ConnectedPlayer
    {
        public ConnectedPlayer(int clientId, string profileId, string nickname)
        {
            ClientId = clientId;
            ProfileId = profileId;
            Nickname = nickname;
        }

        public int ClientId { get; }
        public string ProfileId { get; }
        public string Nickname { get; }
    }
}
