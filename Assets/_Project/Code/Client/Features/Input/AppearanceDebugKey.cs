using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <remarks>
    /// Временная замена экрану редактора персонажа из вехи M9: канал запроса останется тем же.
    /// Номер пресета клиент ведёт свой — сервер получает готовый набор частей и про пресеты не знает.
    /// </remarks>
    public sealed class AppearanceDebugKey : ITickable
    {
        private readonly NetworkManager _network;
        private readonly CharacterPartCatalog _catalog;

        private int _presetIndex;

        public AppearanceDebugKey(NetworkManager network, CharacterPartCatalog catalog)
        {
            _network = network;
            _catalog = catalog;
        }

        public void Tick()
        {
            Keyboard keyboard = Keyboard.current;
            bool isKeyPressed = keyboard != null && keyboard.f4Key.wasPressedThisFrame;

            if (isKeyPressed == false || _network.ClientManager.Started == false)
                return;

            _presetIndex++;
            CharacterPreset preset = _catalog.PresetAt(_presetIndex);

            if (preset == null)
                return;

            RequestAppearance(preset);
        }

        private void RequestAppearance(CharacterPreset preset)
        {
            AppearanceSet appearance = AppearanceSet.FromPreset(preset);
            _network.ClientManager.Broadcast(new AppearanceRequestMessage(appearance));
        }
    }
}
