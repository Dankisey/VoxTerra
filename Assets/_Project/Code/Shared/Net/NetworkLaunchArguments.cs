using System;

namespace _Project.Code.Shared.Net
{
    /// <summary>Выбирает режим запуска; серверная сборка не допускает клиентского режима.</summary>
    public sealed class NetworkLaunchArguments
    {
        public const string LOCAL_ADDRESS = "127.0.0.1";

        private const string HOST_ARGUMENT = "-host";
        private const string CONNECT_ARGUMENT = "-connect";

        public NetworkLaunchRequest Read(string[] arguments, bool isServerBuild)
        {
            int hostIndex = Array.IndexOf(arguments, HOST_ARGUMENT);
            int connectIndex = Array.IndexOf(arguments, CONNECT_ARGUMENT);
            bool hasClientMode = hostIndex >= 0 || connectIndex >= 0;

            if (isServerBuild)
            {
                if (hasClientMode)
                    throw new ArgumentException("Dedicated Server builds do not accept -host or -connect.", nameof(arguments));

                return new NetworkLaunchRequest(NetworkLaunchMode.Server, LOCAL_ADDRESS);
            }

            bool wantsHost = hostIndex >= 0 && (connectIndex < 0 || hostIndex < connectIndex);

            if (wantsHost)
                return new NetworkLaunchRequest(NetworkLaunchMode.Host, LOCAL_ADDRESS);

            if (connectIndex >= 0)
                return new NetworkLaunchRequest(NetworkLaunchMode.Client, AddressAfter(arguments, connectIndex));

            return new NetworkLaunchRequest(NetworkLaunchMode.None, LOCAL_ADDRESS);
        }

        private string AddressAfter(string[] arguments, int argumentIndex)
        {
            int addressIndex = argumentIndex + 1;

            if (addressIndex >= arguments.Length)
                return LOCAL_ADDRESS;

            string address = arguments[addressIndex];
            bool hasAddress = string.IsNullOrWhiteSpace(address) == false && address.StartsWith("-", StringComparison.Ordinal) == false;

            return hasAddress ? address : LOCAL_ADDRESS;
        }
    }
}
