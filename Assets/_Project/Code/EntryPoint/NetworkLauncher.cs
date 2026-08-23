using System;
using FishNet.Managing;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.EntryPoint
{
    /// <summary>
    /// Временный способ поднять хост или подключиться к нему: две горячие клавиши
    /// и аргументы командной строки.
    /// </summary>
    /// <remarks>
    /// Живёт до вехи M9, где появится нормальное меню. Аргументы нужны для запуска второго
    /// экземпляра из консоли: собранному билду некому нажать клавишу.
    ///
    /// H — поднять хост (сервер плюс локальный клиент), J — подключиться к хосту на этой же
    /// машине. Повторные нажатия игнорируются: FishNet на запуск уже запущенного соединения
    /// отвечает ошибкой в консоль.
    /// </remarks>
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

        public void Initialize()
        {
            string[] arguments = Environment.GetCommandLineArgs();

            for (int i = 0; i < arguments.Length; i++)
            {
                if (arguments[i] == HOST_ARGUMENT)
                {
                    StartHost();

                    return;
                }

                if (arguments[i] == CONNECT_ARGUMENT)
                {
                    bool hasAddress = i + 1 < arguments.Length;

                    Join(hasAddress ? arguments[i + 1] : LOCAL_ADDRESS);

                    return;
                }
            }
        }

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

        private bool IsIdle => _network.ServerManager.Started == false && _network.ClientManager.Started == false;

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
