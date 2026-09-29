using _Project.Code.Shared.Combat;
using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    [Game]
    public sealed class HealthComponent : IComponent
    {
        public float Current;
        public float Max;
    }

    [Game]
    public sealed class LastDamagedTickComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class DeathTickComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class RespawnAtTickComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Первый тик без защиты после появления.</summary>
    [Game]
    public sealed class SpawnProtectionUntilTickComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class SpawnPositionComponent : IComponent
    {
        public Unity.Mathematics.float3 Value;
    }

    [Game]
    public sealed class TeamIdComponent : IComponent
    {
        public byte Value;
    }

    /// <summary>Владелец добровольно включил PvP.</summary>
    [Game]
    public sealed class PvPEnabledComponent : IComponent
    {
        public bool Value;
    }

    /// <remarks>Отдельно от защиты появления и кадров рывка; итог выбирает <see cref="CombatInvulnerability"/>.</remarks>
    [Game]
    public sealed class EffectInvulnerabilityUntilTickComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class InvulnerabilityRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public int DurationTicks;
    }

    /// <remarks>Состояние симуляции, а не косметика: по нему ИИ решает, видит ли цель.</remarks>
    [Game]
    public sealed class InvisibleUntilTickComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class InvisibilityRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public int DurationTicks;
    }

    /// <summary>Окно парирования <c>[OpenedAtTick, UntilTick)</c>; израсходованное схлопывается в пустое.</summary>
    /// <remarks>
    /// Начало нужно, потому что удар судится на своём тике, в прошлом: без него удар, сделанный до нажатия
    /// защиты, парировался бы задним числом. С окном хранится, чей это эффект — способность и номер
    /// эффекта в ней: к попаданию открывшее окно действие кончится, а ответ атакующему лежит в том эффекте.
    /// </remarks>
    [Game]
    public sealed class ParryWindowComponent : IComponent
    {
        public uint OpenedAtTick;
        public uint UntilTick;
        public ushort AbilityId;
        public ushort EffectIndex;
    }

    [Game]
    public sealed class ParryRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public int DurationTicks;
        public ushort AbilityId;
        public ushort EffectIndex;
    }

    /// <summary>Ответ атакующему на пойманный удар, отложенный на следующий тик.</summary>
    /// <remarks>
    /// Переживает очистку своего тика намеренно: парирование судится ниже процессоров эффектов,
    /// и ответ выпускается следующим тиком на этапе источников. Уничтожает его тот, кто выпускает.
    /// </remarks>
    [Game]
    public sealed class ParryReplyRequestComponent : IComponent
    {
        public uint ParrierNetworkId;
        public uint AttackerNetworkId;
        public ushort AbilityId;
        public ushort EffectIndex;
    }

    /// <summary>Погашен парированием: урона не будет.</summary>
    [Game]
    public sealed class DamageParriedComponent : IComponent
    {
    }

    [Game]
    public sealed class DeadComponent : IComponent
    {
    }

    [Game]
    public sealed class DamageRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public uint SourceNetworkId;
        public float Amount;

        /// <summary>Вид источника: номера действий, снарядов и статусов пересекаются.</summary>
        public CombatSourceKind SourceKind;

        public ushort DefinitionId;
        public ushort EffectId;
        public ushort DamageTypeId;
        public uint OriginalTick;
        public uint EffectBatchId;

        /// <summary>Ловушка, горение — урон, который никто не наносил рукой; невидимость не снимает.</summary>
        public bool IsIndirect;
    }

    [Game]
    public sealed class DamageValidatedComponent : IComponent
    {
    }

    [Game]
    public sealed class DamagePvPAcceptedComponent : IComponent
    {
    }

    /// <summary>Историческое состояние цели уже проверила лаг-компенсация.</summary>
    [Game]
    public sealed class DamageHistoricalStateValidatedComponent : IComponent
    {
    }

    [Game]
    public sealed class DamageAllowedComponent : IComponent
    {
    }

    /// <summary>Прошедший урон; живёт на запросе один тик.</summary>
    [Game]
    public sealed class DamageAppliedComponent : IComponent
    {
        /// <summary>Сколько здоровья списано: не больше, чем у цели было.</summary>
        public float Amount;

        /// <summary>Полная сила удара с множителями обеих сторон — её показывает цифра над целью.</summary>
        public float FullAmount;
    }

    /// <summary>Итоговые множители урона, как их прислал сервер.</summary>
    /// <remarks>
    /// Только у зеркал чистого клиента: статов там нет, а предсказанная цифра попадания обязана
    /// совпасть с серверной. Где статы есть, их спрашивает <see cref="CombatDamage"/> напрямую.
    /// </remarks>
    [Game]
    public sealed class SyncedDamageMultipliersComponent : IComponent
    {
        public float Dealt;
        public float Taken;
    }

    [Game]
    public sealed class HealRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public uint SourceNetworkId;
        public float Amount;
    }

    [Game]
    public sealed class LifestealRequestComponent : IComponent
    {
        public uint SourceNetworkId;
        public float Fraction;
        public int DurationTicks;
    }

    /// <remarks>На источнике, а не на пачке: урон залпа стрел приходит через несколько тиков.</remarks>
    [Game]
    public sealed class LifestealComponent : IComponent
    {
        public float Fraction;
        public uint ExpiresAtTick;
    }
}
