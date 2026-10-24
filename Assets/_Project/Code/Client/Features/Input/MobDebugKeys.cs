using _Project.Code.Shared.Net.Messages;
using FishNet.Managing;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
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

            if (TryReadRequest(keyboard, out MobDebugRequest request))
                _network.ClientManager.Broadcast(new MobDebugRequestMessage(request));
        }

        private static bool TryReadRequest(Keyboard keyboard, out MobDebugRequest request)
        {
            request = default;
            bool isCtrlHeld = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            bool isShiftHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;

            if (keyboard.f4Key.wasPressedThisFrame)
            {
                request = isShiftHeld ? MobDebugRequest.SpawnCampInFront : MobDebugRequest.SpawnLargeInFront;

                return true;
            }

            bool isPackPressed = keyboard.f1Key.wasPressedThisFrame && isCtrlHeld == false;
            bool isSoloPressed = keyboard.f2Key.wasPressedThisFrame;
            bool isGoblinPressed = keyboard.f1Key.wasPressedThisFrame && isCtrlHeld;
            bool hasSpawnRequest = isPackPressed || isSoloPressed || isGoblinPressed;

            if (hasSpawnRequest == false)
                return false;

            bool isAltHeld = keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed;
            bool isOtherShortcut = (isCtrlHeld && isGoblinPressed == false) || isAltHeld;

            if (isOtherShortcut)
                return false;

            request = isShiftHeld ? MobDebugRequest.SpawnFlyingInFront : MobDebugRequest.SpawnInFront;

            if (isPackPressed)
                request = isShiftHeld ? MobDebugRequest.SpawnFlyingPackInFront : MobDebugRequest.SpawnPackInFront;

            if (isGoblinPressed)
                request = isShiftHeld ? MobDebugRequest.SpawnGoblinPackInFront : MobDebugRequest.SpawnGoblinInFront;

            return true;
        }
    }
}
