using _Project.Code.Shared.Net.Messages;
using FishNet.Managing;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>Отладочный спавн мобов рядом с игроком: волколак, мышь, стая, стрелок, стая стрелков и крупный монстр.</summary>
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

            bool isCtrlHeld = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            bool isShiftHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;

            if (keyboard.f4Key.wasPressedThisFrame)
            {
                MobDebugRequest largeRequest = isShiftHeld ? MobDebugRequest.SpawnCampInFront : MobDebugRequest.SpawnLargeInFront;
                _network.ClientManager.Broadcast(new MobDebugRequestMessage(largeRequest));

                return;
            }

            bool isPackPressed = keyboard.f1Key.wasPressedThisFrame && isCtrlHeld == false;
            bool isSoloPressed = keyboard.f2Key.wasPressedThisFrame;
            bool isRangedPressed = keyboard.f1Key.wasPressedThisFrame && isCtrlHeld;
            bool hasSpawnRequest = isPackPressed || isSoloPressed || isRangedPressed;

            if (hasSpawnRequest == false)
                return;

            bool isAltHeld = keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed;
            bool isOtherShortcut = (isCtrlHeld && isRangedPressed == false) || isAltHeld;

            if (isOtherShortcut)
                return;

            MobDebugRequest request = isShiftHeld ? MobDebugRequest.SpawnFlyingInFront : MobDebugRequest.SpawnInFront;

            if (isPackPressed)
                request = isShiftHeld ? MobDebugRequest.SpawnFlyingPackInFront : MobDebugRequest.SpawnPackInFront;

            if (isRangedPressed)
                request = isShiftHeld ? MobDebugRequest.SpawnRangedPackInFront : MobDebugRequest.SpawnRangedInFront;

            _network.ClientManager.Broadcast(new MobDebugRequestMessage(request));
        }
    }
}
