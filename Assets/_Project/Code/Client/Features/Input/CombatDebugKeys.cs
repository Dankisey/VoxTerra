using _Project.Code.Shared.Net.Messages;
using FishNet.Managing;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    public sealed class CombatDebugKeys : ITickable
    {
        private readonly NetworkManager _network;
        private readonly DesktopKeyBindings _desktopKeyBindings;

        public CombatDebugKeys(NetworkManager network, DesktopKeyBindings desktopKeyBindingsDependency)
        {
            _desktopKeyBindings = desktopKeyBindingsDependency;
            _network = network;
        }

        public void Tick()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null || _network.ClientManager.Started == false)
                return;

            if (keyboard.f9Key.wasPressedThisFrame)
                Send(CombatDebugRequest.NextTeam);

            if (keyboard.f10Key.wasPressedThisFrame)
                Send(CombatDebugRequest.TogglePvP);

            if (_desktopKeyBindings.IsSlotSwapHeld(keyboard))
                SwapPressedSlot(keyboard);
        }

        private void SwapPressedSlot(Keyboard keyboard)
        {
            if (keyboard.qKey.wasPressedThisFrame)
                Send(CombatDebugRequest.NextAbilityInFirstSlot);

            if (keyboard.eKey.wasPressedThisFrame)
                Send(CombatDebugRequest.NextAbilityInSecondSlot);

            if (keyboard.rKey.wasPressedThisFrame)
                Send(CombatDebugRequest.NextAbilityInThirdSlot);
        }

        private void Send(CombatDebugRequest request)
        {
            _network.ClientManager.Broadcast(new CombatDebugRequestMessage(request));
        }
    }
}
