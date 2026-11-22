using System;
using FishNet.Transporting.Tugboat;

namespace _Project.Code.Tests.RuntimeSupport
{
    public sealed class SocketFailingTugboat : Tugboat
    {
        public override bool StartConnection(bool server)
        {
            throw new InvalidOperationException("Client is not running");
        }
    }
}
