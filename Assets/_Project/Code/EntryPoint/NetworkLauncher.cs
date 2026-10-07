using System;
using FishNet.Managing;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.EntryPoint
{
    /// <summary>
    /// H поднимает хост, J подключается к хосту на этой машине. То же из командной строки: <c>-host</c>, <c>-connect [адрес]</c>.
    /// </summary>
    /// <remarks>Временно, до меню в M9. Аргументы нужны второму экземпляру билда: ему некому нажать клавишу.</remarks>
    public sealed class NetworkLauncher : IInitializable, ITickable
    {
        private const string HOST_ARGUMENT = "-host";
        private const string CONNECT_ARGUMENT = "-connect";
        private const string LOCAL_ADDRESS = "127.0.0.1";

        private readonly NetworkManager _network;

        public NetworkLauncher(NetworkManager network)
        {
            _network = network;
        }

        private bool IsIdle => _network.ServerManager.Started == false && _network.ClientManager.Started == false;

        public void Initialize()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int hostIndex = Array.IndexOf(arguments, HOST_ARGUMENT);
            int connectIndex = Array.IndexOf(arguments, CONNECT_ARGUMENT);
            bool wantsHost = hostIndex >= 0 && (connectIndex < 0 || hostIndex < connectIndex);
            bool wantsConnect = connectIndex >= 0 && wantsHost == false;

            if (wantsHost)
                StartHost();
            else if (wantsConnect)
                Join(AddressAfter(arguments, connectIndex));
#if UNITY_SERVER && !UNITY_EDITOR
            else
                _network.ServerManager.StartConnection();
#endif
        }

        /// <remarks>Повторные нажатия игнорируются: FishNet на повторный запуск ругается в консоль.</remarks>
        public void Tick()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null || IsIdle == false)
                return;

            if (keyboard.hKey.wasPressedThisFrame)
                StartHost();

            if (keyboard.jKey.wasPressedThisFrame)
                Join(LOCAL_ADDRESS);
        }

        private static string AddressAfter(string[] arguments, int argumentIndex)
        {
            int addressIndex = argumentIndex + 1;
            bool hasAddress = addressIndex < arguments.Length;

            return hasAddress ? arguments[addressIndex] : LOCAL_ADDRESS;
        }

        private void StartHost()
        {
            _network.ServerManager.StartConnection();
            _network.ClientManager.StartConnection();
        }

        private void Join(string address)
        {
            _network.ClientManager.StartConnection(address);
        }
    }
}
