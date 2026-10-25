using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace _Project.Code.Client.Meta.Session
{
    // Adapter names let the player tell a virtual LAN such as Radmin VPN from the home network.
    public sealed class LocalAddressFinder
    {
        public void Find(List<LocalAddress> addresses)
        {
            addresses.Clear();

            foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                bool isUsable = adapter.OperationalStatus == OperationalStatus.Up && adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback;

                if (isUsable)
                    AddIPv4Addresses(adapter, addresses);
            }
        }

        private void AddIPv4Addresses(NetworkInterface adapter, List<LocalAddress> addresses)
        {
            foreach (UnicastIPAddressInformation unicast in adapter.GetIPProperties().UnicastAddresses)
            {
                bool isIPv4 = unicast.Address.AddressFamily == AddressFamily.InterNetwork;

                if (isIPv4)
                    addresses.Add(new LocalAddress(adapter.Name, unicast.Address.ToString()));
            }
        }
    }
}
