namespace _Project.Code.Shared.Navigation
{

    public enum PathFailure : byte
    {
        None = 0,

        StartNotStandable = 1,

        NodeLimit = 2,

        Unreachable = 3
    }
}
