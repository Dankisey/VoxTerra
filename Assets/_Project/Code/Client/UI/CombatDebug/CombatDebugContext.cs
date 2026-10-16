using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Ability;

namespace _Project.Code.Client.UI.CombatDebug
{
    /// <summary>Всё, что боевому оверлею нужно помимо предсказываемого снимка игрока.</summary>
    public readonly struct CombatDebugContext
    {
        /// <summary>Тик в оси владельца: от него считаются все остатки.</summary>
        public readonly uint Tick;
        public readonly uint NetworkId;
        public readonly byte TeamId;
        public readonly bool IsPvPEnabled;
        public readonly bool HasTeam;
        public readonly long PingMilliseconds;
        public readonly CombatLagCompensationRejectReason RejectReason;
        public readonly bool HasStats;
        public readonly float DamageDealtMultiplier;
        public readonly float DamageTakenMultiplier;

        /// <summary>Сколько модификаторов статов висит. Пусто у чистого клиента: набор модификаторов живёт на сервере.</summary>
        public readonly int? StatModifierCount;

        public readonly uint InvulnerableUntilTick;
        public readonly uint ParryUntilTick;
        public readonly AbilitySlots Abilities;
        public readonly uint InvisibleUntilTick;

        /// <summary>Запас дыхания в тиках; меньше нуля — дыхания у сущности нет.</summary>
        public readonly int BreathTicksLeft;

        public readonly int MaxBreathTicks;

        public CombatDebugContext(
            uint tick,
            uint networkId,
            byte teamId,
            bool isPvPEnabled,
            bool hasTeam,
            long pingMilliseconds,
            CombatLagCompensationRejectReason rejectReason,
            AbilitySlots abilities = default,
            bool hasStats = false,
            float damageDealtMultiplier = 1f,
            float damageTakenMultiplier = 1f,
            int? statModifierCount = null,
            uint invulnerableUntilTick = 0u,
            uint parryUntilTick = 0u,
            uint invisibleUntilTick = 0u,
            int breathTicksLeft = -1,
            int maxBreathTicks = 0
        )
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
            InvulnerableUntilTick = invulnerableUntilTick;
            ParryUntilTick = parryUntilTick;
            InvisibleUntilTick = invisibleUntilTick;
            BreathTicksLeft = breathTicksLeft;
            MaxBreathTicks = maxBreathTicks;
        }
    }
}
