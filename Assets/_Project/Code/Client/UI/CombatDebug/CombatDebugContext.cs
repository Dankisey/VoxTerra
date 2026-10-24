using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Ability;

namespace _Project.Code.Client.UI.CombatDebug
{
    public readonly struct CombatDebugContext
    {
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

        public readonly int? StatModifierCount;

        public readonly uint InvulnerableUntilTick;
        public readonly uint ParryUntilTick;
        public readonly AbilitySlots Abilities;
        public readonly uint InvisibleUntilTick;

        public readonly int BreathTicksLeft;

        public readonly int MaxBreathTicks;

        public readonly int StatusCount;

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
            int maxBreathTicks = 0,
            int statusCount = 0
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
            StatusCount = statusCount;
        }
    }
}
