namespace _Project.Code.Client.UI.GameplayMenus.InviteFriends
{
    public readonly struct InviteAddress
    {
        public InviteAddress(string address, string adapterName)
        {
            Address = address;
            AdapterName = adapterName;
        }

        public string Address { get; }
        public string AdapterName { get; }
    }
}
