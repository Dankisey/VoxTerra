namespace _Project.Code.Shared.Net
{
    public readonly struct NetworkLaunchRequest
    {
        public NetworkLaunchRequest(NetworkLaunchMode mode, string address)
        {
            Mode = mode;
            Address = address;
        }

        public NetworkLaunchMode Mode { get; }
        public string Address { get; }
    }
}
