namespace _Project.Code.Shared.Net.Replication
{
    /// <summary>Что случилось с компонентом: в пакете за номером компонента идёт этот байт.</summary>
    public enum ReplicationOperation : byte
    {
        Removed = 0,
        Set = 1
    }
}
