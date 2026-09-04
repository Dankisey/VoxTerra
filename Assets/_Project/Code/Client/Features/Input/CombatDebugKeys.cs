using _Project.Code.Shared.Net;
using FishNet.Managing;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>
    /// Отладочные клавиши боя: F9 меняет команду, F10 переключает флаг PvP,
    /// Alt или Ctrl с Q, E или R перебирает способности в этом слоте.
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
    /// Перебор слота повешен на <b>ту же клавишу, которой слот применяется</b>, только
    /// с Alt: так не приходится помнить вторую раскладку. Alt при этом не запускает саму
    /// способность — нажатие с модификатором отдаётся перебору целиком, иначе каждая смена
    /// слота тратила бы заряд.
    ///
    /// В вехе M5 полноценного UI выбора команды и окна способностей нет сознательно,
    /// и эти клавиши уйдут вместе с их появлением.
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

            if (IsSlotSwapHeld(keyboard) == false)
                return;

            if (keyboard.qKey.wasPressedThisFrame)
                Send(CombatDebugRequest.NextAbilityInFirstSlot);

            if (keyboard.eKey.wasPressedThisFrame)
                Send(CombatDebugRequest.NextAbilityInSecondSlot);

            if (keyboard.rKey.wasPressedThisFrame)
                Send(CombatDebugRequest.NextAbilityInThirdSlot);
        }

        /// <summary>Зажат ли модификатор перебора слотов.</summary>
        /// <remarks>
        /// Модификаторов два, и это не роскошь: <b>Alt с R до игры не доходит вовсе</b> —
        /// его перехватывает оверлей поверх окна (у NVIDIA этим сочетанием включается запись).
        /// Проверено пользователем: Alt с Q и E работает, Alt с R не работает ни левым, ни
        /// правым. Ctrl этой беды лишён, и им перебирается любой слот.
        /// </remarks>
        private static bool IsSlotSwapHeld(Keyboard keyboard)
        {
            return keyboard.leftAltKey.isPressed
                || keyboard.rightAltKey.isPressed
                || keyboard.leftCtrlKey.isPressed
                || keyboard.rightCtrlKey.isPressed;
        }

        private void Send(CombatDebugRequest request)
        {
            _network.ClientManager.Broadcast(new CombatDebugRequestMessage(request));
        }
    }
}
