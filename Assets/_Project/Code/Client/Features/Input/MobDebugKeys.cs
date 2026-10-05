using _Project.Code.Shared.Net;
using FishNet.Managing;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>F2 просит волколака перед игроком, Shift+F2 — летучую мышь. Ctrl+F2 занят показом путей (<c>MobDebugDisplay</c>).</summary>
    /// <remarks>
    /// Временная, до спавна лагерями на шаге 9 вехи M7. Клиент только просит: сущность создаёт
    /// сервер, и до всех она доезжает обычным спавном сетевого объекта.
    /// </remarks>
    public sealed class MobDebugKeys : ITickable
    {
        private readonly NetworkManager _network;

        public MobDebugKeys(NetworkManager network)
        {
            _network = network;
        }

        public void Tick()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null || _network.ClientManager.Started == false)
                return;

            if (keyboard.f2Key.wasPressedThisFrame == false)
                return;

            bool isCtrlHeld = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;

            if (isCtrlHeld)
                return;

            bool isShiftHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            MobDebugRequest request = isShiftHeld ? MobDebugRequest.SpawnFlyingInFront : MobDebugRequest.SpawnInFront;
            _network.ClientManager.Broadcast(new MobDebugRequestMessage(request));
        }
    }
}
