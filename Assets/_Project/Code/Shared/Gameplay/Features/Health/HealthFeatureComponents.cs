using _Project.Code.Shared.Combat;
using Entitas;
using Entitas.CodeGeneration.Attributes;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    [Game, Replicated]
    public sealed class HealthComponent : IComponent
    {
        public float Current;
        public float Max;
    }

    [Game, Replicated]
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

    [Game]
    public sealed class SpawnPositionComponent : IComponent
    {
        public Unity.Mathematics.float3 Value;
    }

    [Game, Replicated]
    public sealed class TeamIdComponent : IComponent
    {
        public byte Value;
    }

    /// <summary>Владелец добровольно включил PvP.</summary>
    [Game, Replicated]
    public sealed class PvPEnabledComponent : IComponent
    {
        public bool Value;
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
        public ushort EffectSetId;
    }

    /// <summary>Пилота раскрытого планера задело прямым уроном: следующим тиком он получает эффекты попадания планера.</summary>
    /// <remarks>
    /// Урон списывается ниже процессоров эффектов, поэтому ответ откладывается, как ответ парирования.
    /// Набор эффектов задаёт GlideSettings; прерывание само складывает планер. Уничтожает запрос тот, кто выпускает.
    /// </remarks>
    [Game]
    public sealed class GliderHitReplyRequestComponent : IComponent
    {
        public uint PilotNetworkId;
        public uint AttackerNetworkId;
    }

    /// <summary>Тик удара, который поймало окно парирования; ноль — не ловило ни разу.</summary>
    /// <remarks>
    /// Пойманный удар снимает окно, и срок в мосту обнуляется тем же тиком. Предсказание, которое
    /// судит этот удар позже в кадре, — на хосте так всегда — узнаёт его по этому тику.
    /// </remarks>
    [Game, Replicated]
    public sealed class ParryCaughtAtTickComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Погашен парированием: урона не будет.</summary>
    [Game]
    public sealed class DamageParriedComponent : IComponent
    {
    }

    [Game, Replicated]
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

    [Game]
    public sealed class HealRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public uint SourceNetworkId;
        public float Amount;
    }
}
