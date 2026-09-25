using _Project.Code.Shared.Combat;
using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Текущее и максимальное здоровье сущности.</summary>
    [Game]
    public sealed class HealthComponent : IComponent
    {
        public float Current;
        public float Max;
    }

    /// <summary>Последний тик, в котором сущность получила урон.</summary>
    [Game]
    public sealed class LastDamagedTickComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Тик, в котором сущность умерла последний раз.</summary>
    [Game]
    public sealed class DeathTickComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Тик, с которого мёртвая сущность снова может появиться.</summary>
    [Game]
    public sealed class RespawnAtTickComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Первая граница тика без защиты после появления.</summary>
    [Game]
    public sealed class SpawnProtectionUntilTickComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Авторитетная точка, в которую возвращается сущность при возрождении.</summary>
    [Game]
    public sealed class SpawnPositionComponent : IComponent
    {
        public Unity.Mathematics.float3 Value;
    }

    /// <summary>Команда сущности для фильтра friendly fire.</summary>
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

    /// <summary>До какого тика цель неуязвима из-за применённого к ней эффекта.</summary>
    /// <remarks>
    /// Отдельно от защиты появления и от кадров рывка: у каждого источника свой срок, и
    /// складывать их в одно поле нельзя — дым, выданный во время рывка, обрезал бы кадры
    /// рывка своим более ранним концом. Итоговую границу выбирает
    /// <see cref="CombatInvulnerability"/>, беря самый поздний срок.
    /// </remarks>
    [Game]
    public sealed class EffectInvulnerabilityUntilTickComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Запрос выдать цели неуязвимость на срок.</summary>
    [Game]
    public sealed class InvulnerabilityRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public int DurationTicks;
    }

    /// <summary>До какого тика сущность невидима.</summary>
    /// <remarks>
    /// Состояние симуляции, а не косметика: по нему чужой ИИ решает, видит ли он цель,
    /// и его же снимает любой прошедший урон. Клиенту оно едет отдельным полем моста,
    /// потому что рисовать призрака обязаны все, кто его видит, а не только владелец.
    /// </remarks>
    [Game]
    public sealed class InvisibleUntilTickComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Запрос сделать цель невидимой на срок.</summary>
    [Game]
    public sealed class InvisibilityRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public int DurationTicks;
    }

    /// <summary>Открытое окно парирования и сдача, которую получит атакующий.</summary>
    /// <remarks>
    /// Сдача хранится вместе с окном, а не берётся из определения способности в момент
    /// удара: окно могла открыть любая способность со своими числами, а к моменту попадания
    /// действие уже кончилось и спросить его не у кого.
    /// </remarks>
    [Game]
    public sealed class ParryWindowComponent : IComponent
    {
        public uint UntilTick;
        public int StaggerTicks;
    }

    /// <summary>Запрос открыть цели окно парирования.</summary>
    [Game]
    public sealed class ParryRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public int DurationTicks;
        public int StaggerTicks;
    }

    /// <summary>Запрос был погашен парированием: урона не будет.</summary>
    [Game]
    public sealed class DamageParriedComponent : IComponent
    {
    }

    /// <summary>Сущность мертва и не принимает обычный ввод.</summary>
    [Game]
    public sealed class DeadComponent : IComponent
    {
    }

    /// <summary>Запрос применить один атомарный урон к сетевой цели.</summary>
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

        /// <summary>Урон, который никто не наносил рукой: из ловушки, из горения.</summary>
        /// <remarks>
        /// Нужен здесь, а не только в данных эффекта: решение «выводить ли из невидимости»
        /// принимается там, где урон уже списан, и до определения эффекта оттуда не дотянуться.
        /// </remarks>
        public bool IsIndirect;
    }

    /// <summary>Запрос прошёл базовую проверку формы и ссылок.</summary>
    [Game]
    public sealed class DamageValidatedComponent : IComponent
    {
    }

    /// <summary>Запрос прошёл фильтр команд и добровольного PvP.</summary>
    [Game]
    public sealed class DamagePvPAcceptedComponent : IComponent
    {
    }

    /// <summary>Историческое состояние цели уже проверено lag-compensation слоем.</summary>
    [Game]
    public sealed class DamageHistoricalStateValidatedComponent : IComponent
    {
    }

    /// <summary>Запрос прошёл защиту появления и кадры неуязвимости.</summary>
    [Game]
    public sealed class DamageAllowedComponent : IComponent
    {
    }

    /// <summary>Урон, реально применённый к цели; живёт на request-entity один тик.</summary>
    [Game]
    public sealed class DamageAppliedComponent : IComponent
    {
        public float Amount;
    }

    [Game]
    public sealed class HealRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public uint SourceNetworkId;
        public float Amount;
    }

    /// <summary>Запрос открыть источнику окно вампиризма.</summary>
    [Game]
    public sealed class LifestealRequestComponent : IComponent
    {
        public uint SourceNetworkId;
        public float Fraction;
        public int DurationTicks;
    }

    /// <summary>Открытое окно вампиризма: доля возвращаемого урона и его последний тик.</summary>
    /// <remarks>
    /// Окно живёт на источнике, а не на пачке эффектов: урон залпа стрел приходит через
    /// несколько тиков после применения способности, и привязка к одной эмиссии его потеряла бы.
    /// </remarks>
    [Game]
    public sealed class LifestealComponent : IComponent
    {
        public float Fraction;
        public uint ExpiresAtTick;
    }
}
