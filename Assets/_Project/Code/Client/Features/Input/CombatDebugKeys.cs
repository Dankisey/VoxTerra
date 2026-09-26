using _Project.Code.Shared.Net;
using FishNet.Managing;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>
    /// F9 меняет команду, F10 переключает PvP, Alt или Ctrl с Q, E или R перебирает способности в слоте.
    /// </summary>
    /// <remarks>
    /// Временная замена окну выбора команды и способностей. Результат приезжает полями моста
    /// и виден в оверлее на F8.
    /// </remarks>
    public sealed class CombatDebugKeys : ITickable
    {
        private readonly NetworkManager _network;

        public CombatDebugKeys(NetworkManager network)
        {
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

            if (DesktopKeyBindings.IsSlotSwapHeld(keyboard))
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
