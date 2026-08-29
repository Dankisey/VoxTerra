using _Project.Code.Shared.Combat;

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

        public CombatDebugContext(
            uint tick,
            uint networkId,
            byte teamId,
            bool isPvPEnabled,
            bool hasTeam,
            long pingMilliseconds,
            CombatLagCompensationRejectReason rejectReason)
        {
            Tick = tick;
            NetworkId = networkId;
            TeamId = teamId;
            IsPvPEnabled = isPvPEnabled;
            HasTeam = hasTeam;
            PingMilliseconds = pingMilliseconds;
            RejectReason = rejectReason;
        }
    }
}
