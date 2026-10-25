using System;
using System.Globalization;
using _Project.Code.Shared.Net.Session;

namespace _Project.Code.Shared.Net.Launch
{
    public sealed class NetworkLaunchArguments
    {
        public const string LOCAL_ADDRESS = "127.0.0.1";

        private const string HOST_ARGUMENT = "-host";
        private const string CONNECT_ARGUMENT = "-connect";
        private const string PORT_ARGUMENT = "-port";
        private const string SEED_ARGUMENT = "-seed";
        private const string MAX_PLAYERS_ARGUMENT = "-maxplayers";
        private const string OPTION_PREFIX = "-";

        public NetworkLaunchRequest Read(string[] arguments, bool isServerBuild)
        {
            NetworkLaunchRequest request = ReadMode(arguments, isServerBuild);

            return ReadSessionValues(arguments, request);
        }

        private NetworkLaunchRequest ReadMode(string[] arguments, bool isServerBuild)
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
                return new NetworkLaunchRequest(NetworkLaunchMode.Client, ValueAfter(arguments, connectIndex) ?? LOCAL_ADDRESS);

            return new NetworkLaunchRequest(NetworkLaunchMode.None, LOCAL_ADDRESS);
        }

        private NetworkLaunchRequest ReadSessionValues(string[] arguments, NetworkLaunchRequest request)
        {
            int portIndex = Array.IndexOf(arguments, PORT_ARGUMENT);
            int seedIndex = Array.IndexOf(arguments, SEED_ARGUMENT);
            int maxPlayersIndex = Array.IndexOf(arguments, MAX_PLAYERS_ARGUMENT);

            if (portIndex >= 0)
                request = request.WithPort(PortAfter(arguments, portIndex));

            if (seedIndex >= 0)
                request = request.WithSeedText(RequiredValueAfter(arguments, seedIndex, SEED_ARGUMENT));

            if (maxPlayersIndex >= 0)
                request = request.WithMaxPlayers(MaxPlayersAfter(arguments, maxPlayersIndex));

            return request;
        }

        private ushort PortAfter(string[] arguments, int argumentIndex)
        {
            string text = RequiredValueAfter(arguments, argumentIndex, PORT_ARGUMENT);
            bool isPort = ushort.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out ushort port) && port > 0;

            if (isPort == false)
                throw new ArgumentException($"{PORT_ARGUMENT} expects a number from 1 to {ushort.MaxValue}, got '{text}'.", nameof(arguments));

            return port;
        }

        private int MaxPlayersAfter(string[] arguments, int argumentIndex)
        {
            string text = RequiredValueAfter(arguments, argumentIndex, MAX_PLAYERS_ARGUMENT);
            bool isNumber = int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int maxPlayers);
            bool isInRange = isNumber && maxPlayers >= SessionLimits.MIN_PLAYERS && maxPlayers <= SessionLimits.MAX_PLAYERS;

            if (isInRange == false)
                throw new ArgumentException($"{MAX_PLAYERS_ARGUMENT} expects a number from {SessionLimits.MIN_PLAYERS} to {SessionLimits.MAX_PLAYERS}, got '{text}'.", nameof(arguments));

            return maxPlayers;
        }

        private string RequiredValueAfter(string[] arguments, int argumentIndex, string argument)
        {
            string value = ValueAfter(arguments, argumentIndex);

            if (value == null)
                throw new ArgumentException($"{argument} needs a value.", nameof(arguments));

            return value;
        }

        private string ValueAfter(string[] arguments, int argumentIndex)
        {
            int valueIndex = argumentIndex + 1;

            if (valueIndex >= arguments.Length)
                return null;

            string value = arguments[valueIndex];

            if (string.IsNullOrWhiteSpace(value))
                return null;

            bool isOption = value.StartsWith(OPTION_PREFIX, StringComparison.Ordinal);
            bool isNegativeNumber = isOption && value.Length > OPTION_PREFIX.Length && char.IsDigit(value[OPTION_PREFIX.Length]);

            return isOption == false || isNegativeNumber ? value : null;
        }
    }
}
