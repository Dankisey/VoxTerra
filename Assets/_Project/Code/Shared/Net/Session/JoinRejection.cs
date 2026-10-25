namespace _Project.Code.Shared.Net.Session
{
    public enum JoinRejection : byte
    {
        None = 0,
        BuildVersion = 1,
        ReplicationSchema = 2,
        CombatContent = 3,
        AlreadyConnected = 4,
        ServerFull = 5,
        InvalidNickname = 6,
        InvalidProfile = 7,
        SessionNotOpen = 8
    }
}
