namespace _Project.Code.Client.Meta.Session
{
    public enum SessionEndReason
    {
        None,
        Left,
        HostClosed,
        ConnectionLost,
        Rejected,
        NoAnswer,
        StartFailed,
        LocalContentInvalid,
        LocalConnectionFailed,
        StartError
    }
}
