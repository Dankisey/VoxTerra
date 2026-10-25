using System;

namespace _Project.Code.Shared.Net.Session
{
    // A random number per running game. The host's own client sends it, so the server knows that client while
    // FishNet still reports it as remote during authentication.
    public sealed class ProcessKey
    {
        private const int FIRST_BYTE = 0;

        public ulong Value { get; } = BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), FIRST_BYTE);

        public bool IsThisProcess(ulong key)
        {
            return key != 0UL && key == Value;
        }
    }
}
