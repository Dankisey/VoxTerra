using _Project.Code.Shared.Net;
using FishNet.Managing;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>
    /// Отладочные клавиши боя: F9 меняет команду, F10 переключает флаг PvP.
    /// </summary>
    /// <remarks>
    /// Нужны затем, чтобы было чем проверить таблицу PvP вдвоём: без них оба игрока
    /// навсегда остаются в команде ноль с выключенным флагом, и ни одна ветка фильтра
    /// не проверяется живьём.
    ///
    /// Клавиша <b>ничего не меняет у себя</b>, а шлёт намерение: результат придёт обратно
    /// синхронизируемым полем моста, тем же путём, каким его увидят остальные. Видно его
    /// в боевом оверлее на F8.
    ///
    /// В вехе M5 полноценного UI выбора команды нет сознательно, и эти клавиши уйдут
    /// вместе с его появлением.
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
        }

        private void Send(CombatDebugRequest request)
        {
            _network.ClientManager.Broadcast(new CombatDebugRequestMessage(request));
        }
    }
}
