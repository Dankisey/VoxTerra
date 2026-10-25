using System;
using FishNet.Authenticating;
using FishNet.Connection;

namespace _Project.Code.Server.Net.Session
{
    // FishNet requires the authenticator on the NetworkManager object; JoinGate makes the decisions.
    public sealed class JoinAuthenticator : Authenticator
    {
        public override event Action<NetworkConnection, bool> OnAuthenticationResult;

        public void Accept(NetworkConnection connection)
        {
            OnAuthenticationResult?.Invoke(connection, true);
        }

        public void Reject(NetworkConnection connection)
        {
            OnAuthenticationResult?.Invoke(connection, false);
        }
    }
}
