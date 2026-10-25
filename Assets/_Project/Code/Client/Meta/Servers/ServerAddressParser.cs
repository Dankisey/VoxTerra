using System.Globalization;
using _Project.Code.Shared.Net.Session;

namespace _Project.Code.Client.Meta.Servers
{
    // Accepts "host" or "host:port"; IPv6 is not supported, its colons would read as a port.
    public sealed class ServerAddressParser
    {
        public const string INVALID_ADDRESS_TEXT = "Enter an address such as 26.12.0.5 or 26.12.0.5:7771.";
        private const char PORT_SEPARATOR = ':';

        public bool TryParse(string text, out string address, out ushort port)
        {
            address = null;
            port = SessionLimits.DEFAULT_PORT;
            string trimmed = text == null ? string.Empty : text.Trim();
            int separatorIndex = trimmed.IndexOf(PORT_SEPARATOR);
            bool hasPort = separatorIndex >= 0;
            string host = hasPort ? trimmed.Substring(0, separatorIndex) : trimmed;

            if (IsHost(host) == false)
                return false;

            if (hasPort && TryReadPort(trimmed.Substring(separatorIndex + 1), out port) == false)
                return false;

            address = host;

            return true;
        }

        public string Format(string address, ushort port)
        {
            return address + PORT_SEPARATOR + port.ToString(CultureInfo.InvariantCulture);
        }

        private bool IsHost(string host)
        {
            if (host.Length == 0)
                return false;

            foreach (char character in host)
            {
                bool isAllowed = char.IsLetterOrDigit(character) || character == '.' || character == '-' || character == '_';

                if (isAllowed == false)
                    return false;
            }

            return true;
        }

        private bool TryReadPort(string text, out ushort port)
        {
            bool isNumber = ushort.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out port);

            return isNumber && port > 0;
        }
    }
}
