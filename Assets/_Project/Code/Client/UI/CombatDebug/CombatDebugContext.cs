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

        /// <summary>Множители урона своей сущности: их пишут клич и метка.</summary>
        /// <remarks>
        /// Читаются с сущности, а не из снимка: статы в reconcile не едут, и слать их ради
        /// отладки дороже, чем это стоит. Поэтому строка живёт там же, где причина отказа
        /// лаг-компенсации, — в процессе, где крутится сервер. У чистого клиента прочерк.
        /// </remarks>
        public readonly bool HasStats;

        public readonly float DamageDealtMultiplier;

        public readonly float DamageTakenMultiplier;

        /// <summary>Сколько модификаторов статов висит на сущности прямо сейчас.</summary>
        public readonly int StatModifierCount;

        /// <summary>До какого тика цель нельзя ранить эффектом: дым, отскок и всё, что их выдаёт.</summary>
        /// <remarks>
        /// Единственный признак дыма и отскока на экране. Косметики у них нет вовсе, и без
        /// этого числа обе способности проверяются вслепую: «не успел» и «не работает»
        /// выглядят одинаково.
        /// </remarks>
        public readonly uint EffectInvulnerableUntilTick;

        /// <summary>До какого тика открыто окно парирования.</summary>
        public readonly uint ParryUntilTick;

        /// <summary>Что стоит в слотах прямо сейчас. Пустой слот — законное состояние.</summary>
        /// <remarks>
        /// Нужно ради отладочного перебора слотов: без имён он идёт вслепую, а по одним
        /// зарядам не понять, какую именно способность сейчас держит слот.
        /// </remarks>
        public readonly AbilitySlots Abilities;

        /// <summary>До какого тика игрок невидим: без этого числа дым проверяется вслепую.</summary>
        public readonly uint InvisibleUntilTick;

        public CombatDebugContext(
            uint tick,
            uint networkId,
            byte teamId,
            bool isPvPEnabled,
            bool hasTeam,
            long pingMilliseconds,
            CombatLagCompensationRejectReason rejectReason,
            AbilitySlots abilities = default(AbilitySlots),
            bool hasStats = false,
            float damageDealtMultiplier = 1f,
            float damageTakenMultiplier = 1f,
            int statModifierCount = 0,
            uint effectInvulnerableUntilTick = 0u,
            uint parryUntilTick = 0u,
            uint invisibleUntilTick = 0u)
        {
            Tick = tick;
            NetworkId = networkId;
            TeamId = teamId;
            IsPvPEnabled = isPvPEnabled;
            HasTeam = hasTeam;
            PingMilliseconds = pingMilliseconds;
            RejectReason = rejectReason;
            Abilities = abilities;
            HasStats = hasStats;
            DamageDealtMultiplier = damageDealtMultiplier;
            DamageTakenMultiplier = damageTakenMultiplier;
            StatModifierCount = statModifierCount;
            EffectInvulnerableUntilTick = effectInvulnerableUntilTick;
            ParryUntilTick = parryUntilTick;
            InvisibleUntilTick = invisibleUntilTick;
        }
    }
}
