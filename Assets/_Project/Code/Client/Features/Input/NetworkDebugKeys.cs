using _Project.Code.Shared.Net.Launch;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>Временный ввод H/J до появления меню подключения.</summary>
    public sealed class NetworkDebugKeys : ITickable
    {
        private readonly INetworkLauncher _launcher;

        public NetworkDebugKeys(INetworkLauncher launcher)
        {
            _launcher = launcher;
        }

        public void Tick()
        {
            Keyboard keyboard = Keyboard.current;
            bool canReadInput = keyboard != null && _launcher.IsIdle;

            if (canReadInput == false)
                return;

            if (keyboard.hKey.wasPressedThisFrame)
                _launcher.TryStartHost();
            else if (keyboard.jKey.wasPressedThisFrame)
                _launcher.TryJoin(NetworkLaunchArguments.LOCAL_ADDRESS);
        }
    }
}
