using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;

namespace _Project.Code.Client.UI.CombatDebug
{
    /// <summary>
    /// Всё, что боевому оверлею нужно помимо предсказываемого снимка игрока.
    /// </summary>
    /// <remarks>
    /// Отдельным типом, а не шестью параметрами: числа здесь приходят из четырёх разных
    /// мест — FishNet, сущность, серверная история, — и подписанное поле читается на месте
    /// вызова лучше, чем шестой аргумент подряд.
    /// </remarks>
    public readonly struct CombatDebugContext
    {
        /// <summary>Тик в оси владельца: с ним сравниваются все границы из снимка.</summary>
        public readonly uint Tick;

        public readonly uint NetworkId;

        public readonly byte TeamId;

        public readonly bool IsPvPEnabled;

        /// <summary>Приехала ли команда: до связи с сущностью её нет.</summary>
        public readonly bool HasTeam;

        public readonly long PingMilliseconds;

        /// <summary>Причина последнего отказа лаг-компенсации, известная в этом процессе.</summary>
        public readonly CombatLagCompensationRejectReason RejectReason;

        /// <summary>Что стоит в слотах прямо сейчас. Пустой слот — законное состояние.</summary>
        /// <remarks>
        /// Нужно ради отладочного перебора слотов: без имён он идёт вслепую, а по одним
        /// зарядам не понять, какую именно способность сейчас держит слот.
        /// </remarks>
        public readonly AbilitySlots Abilities;

        public CombatDebugContext(
            uint tick,
            uint networkId,
            byte teamId,
            bool isPvPEnabled,
            bool hasTeam,
            long pingMilliseconds,
            CombatLagCompensationRejectReason rejectReason,
            AbilitySlots abilities = default(AbilitySlots))
        {
            Tick = tick;
            NetworkId = networkId;
            TeamId = teamId;
            IsPvPEnabled = isPvPEnabled;
            HasTeam = hasTeam;
            PingMilliseconds = pingMilliseconds;
            RejectReason = rejectReason;
            Abilities = abilities;
        }
    }
}
