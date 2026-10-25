namespace _Project.Code.Client.Meta.Session
{
    public readonly struct LocalAddress
    {
        public LocalAddress(string adapterName, string address)
        {
            AdapterName = adapterName;
            Address = address;
        }

        public string AdapterName { get; }
        public string Address { get; }
    }
}
