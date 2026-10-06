using _Project.Code.Shared.Net;
using FishNet.Managing;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>F2 просит волколака, Shift+F2 — мышь; F1 / Shift+F1 — стаю из 12. Ctrl+F2 показывает пути (<c>MobDebugDisplay</c>).</summary>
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

            bool isPackPressed = keyboard.f1Key.wasPressedThisFrame;
            bool isSoloPressed = keyboard.f2Key.wasPressedThisFrame;
            bool hasSpawnRequest = isPackPressed || isSoloPressed;

            if (hasSpawnRequest == false)
                return;

            bool isCtrlHeld = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            bool isAltHeld = keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed;
            bool isOtherShortcut = isCtrlHeld || isAltHeld;

            if (isOtherShortcut)
                return;

            bool isShiftHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            MobDebugRequest request = isShiftHeld ? MobDebugRequest.SpawnFlyingInFront : MobDebugRequest.SpawnInFront;

            if (isPackPressed)
                request = isShiftHeld ? MobDebugRequest.SpawnFlyingPackInFront : MobDebugRequest.SpawnPackInFront;

            _network.ClientManager.Broadcast(new MobDebugRequestMessage(request));
        }
    }
}
