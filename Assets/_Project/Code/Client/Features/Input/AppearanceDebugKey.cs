using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>
    /// Отладочная клавиша: просит у сервера следующий пресет внешности из каталога.
    /// </summary>
    /// <remarks>
    /// Нужна ровно затем, чтобы было чем проверить критерий вехи «два игрока с разными
    /// персонажами видят друг друга». В вехе M9 её место займёт экран редактора персонажа,
    /// и канал запроса останется тем же — меняется только тот, кто его дёргает.
    ///
    /// Клавиша <b>ничего не меняет у себя</b>, а шлёт намерение: внешность придёт обратно
    /// синхронизируемым полем моста, тем же путём, каким её увидят остальные. Поставить её
    /// себе локально означало бы разъезд между тем, что видит игрок, и тем, что видят другие.
    ///
    /// Номер пресета клиент ведёт свой и по кругу. Совпадать с чужим ему незачем: сервер
    /// получает готовый набор частей, а не номер пресета, и про пресеты вообще не знает.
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

            if (keyboard == null || keyboard.f4Key.wasPressedThisFrame == false)
                return;

            if (_network.ClientManager.Started == false)
                return;

            _presetIndex++;

            CharacterPreset preset = _catalog.PresetAt(_presetIndex);

            if (preset == null)
                return;

            _network.ClientManager.Broadcast(new AppearanceRequestMessage(AppearanceSet.FromPreset(preset)));
        }
    }
}
