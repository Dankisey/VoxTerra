using Entitas;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour
{
    /// <summary>Где существо в графе своего поведения и когда оно решит заново.</summary>
    /// <remarks>
    /// Номер состояния — место в списке загруженного ассета вида; на диск и в сеть он не идёт.
    /// <c>MobBrain.NOT_STARTED</c> — существо только появилось и ещё не входило в начальное состояние.
    /// Пишет только <c>DecideMobBehaviourSystem</c>.
    /// </remarks>
    [Game]
    public sealed class MobBehaviourStateComponent : IComponent
    {
        public int StateIndex;
        public uint EnteredAtTick;
        public uint NextDecisionTick;
    }

    /// <summary>Враг, на которого существо охотится: кто и где его видели последний раз.</summary>
    /// <remarks>
    /// Нет компонента — врага нет. Пишет только <c>DecideMobBehaviourSystem</c>.
    /// <c>IsProvoked</c> — враг не по фракции: он ударил существо или его стаю. Прямой удар хранится отдельно
    /// в <c>MobAttackers</c> до полного лечения; сигнал стаи живёт в обычной памяти цели.
    /// </remarks>
    [Game]
    public sealed class MobTargetComponent : IComponent
    {
        public uint NetworkId;
        public float3 LastSeenPosition;
        public uint LastSeenTick;
        public bool IsProvoked;
    }

    /// <summary>Кого существо видит при последнем взгляде.</summary>
    /// <remarks>Нет компонента — не видит никого. Пишет только <c>SenseMobTargetsSystem</c>, к сроку решения.</remarks>
    [Game]
    public sealed class MobSightComponent : IComponent
    {
        public uint NetworkId;
        public float3 Position;
    }

    /// <summary>Кто последним ударил существо: где он был и когда.</summary>
    /// <remarks>
    /// Ударивший становится целью и без взгляда — со спины, из-за угла, издалека. Пишет только
    /// <c>NoticeMobAttackersSystem</c>; все нападавшие живут в <c>MobAttackers</c>, этот сигнал сохраняет
    /// последнее попадание для оповещения стаи.
    /// </remarks>
    /// <remarks><c>IsProvoked</c> — ударил не враг по фракции, а нейтрал: удар делает его врагом (провокация).</remarks>
    [Game]
    public sealed class MobAttackedByComponent : IComponent
    {
        public uint NetworkId;
        public float3 Position;
        public uint Tick;
        public bool IsProvoked;
    }

    /// <summary>Все прямые нападавшие после последнего полного лечения.</summary>
    /// <remarks>
    /// Записи — значения без ссылок на сущности; забывание текущей цели их не снимает.
    /// Единственный владелец — <c>NoticeMobAttackersSystem</c>. Массив заменяется целиком.
    /// После полного лечения пустой массив и <c>ClearedAtTick</c> исключают старую личную провокацию
    /// и старые сигналы стаи; свежий сигнал после лечения остаётся допустимым.
    /// </remarks>
    [Game]
    public sealed class MobAttackersComponent : IComponent
    {
        public MobAttackerMemory[] Value;
        public uint ClearedAtTick;
    }

    /// <summary>Нападавший и последняя известная точка; давняя отметка удара остаётся для выбора видимой цели.</summary>
    /// <remarks><c>Tick</c> — тик точки, <c>LastHitTick</c> — тик последнего прямого урона и проверка жизни источника.</remarks>
    public struct MobAttackerMemory
    {
        public uint NetworkId;
        public float3 Position;
        public uint Tick;
        public uint LastHitTick;
        public bool IsProvoked;
    }

    /// <summary>Врага, до которого существо так и не нашло пути, оно до срока не замечает.</summary>
    /// <remarks>
    /// Без этого сдавшееся существо видело бы того же игрока на том же уступе через тик и снова бросалось бы искать путь.
    /// Удар этого врага возвращает погоню. Пишет только <c>DecideMobBehaviourSystem</c>, читает и зрение.
    /// </remarks>
    [Game]
    public sealed class MobIgnoredTargetComponent : IComponent
    {
        public uint NetworkId;
        public uint UntilTick;
    }

    /// <summary>Стрелку мешает свой: ко всем точкам на теле цели на линии огня стоит не-враг.</summary>
    /// <remarks>
    /// <c>StepAside</c> — единичное направление по земле прочь от мешающего: туда стрелок шагает.
    /// Нет компонента — линия открыта или закрыта только блоками. Пишет только <c>CheckMobShotLinesSystem</c>.
    /// </remarks>
    [Game]
    public sealed class MobShotBlockedComponent : IComponent
    {
        public float3 StepAside;
    }

    /// <summary>Куда существо решило идти.</summary>
    /// <remarks>Нет компонента — стоит. Пишет поведение; как дойти, решает рулёжка.</remarks>
    [Game]
    public sealed class MobMoveGoalComponent : IComponent
    {
        public float3 Point;
        public float SpeedShare;
        public float StopDistance;
    }

    /// <summary>Куда существо смотрит независимо от направления своего шага.</summary>
    /// <remarks>Пишет только <c>DecideMobBehaviourSystem</c>; поворот остаётся у системы движения.</remarks>
    [Game]
    public sealed class MobLookGoalComponent : IComponent
    {
        public float3 Point;
        public bool WhileMoving;
    }

    /// <summary>Существо дошло до точки, куда шло, или ближе подойти нельзя.</summary>
    /// <remarks>Флаг рулёжки: его ставит и снимает она, поведение только читает.</remarks>
    [Game]
    public sealed class MobArrivedComponent : IComponent
    {
    }

    /// <summary>Наложить на себя или снять свой статус — например, неуязвимость на дороге домой.</summary>
    /// <remarks>
    /// Отложенный путь: поведение решает после статусов и здоровья, и обычный запрос очистка сняла бы
    /// до обработки. Этот переживает очистку; в начале следующего тика <c>RequestMobStatusesAndHealsSystem</c>
    /// переводит его в обычные запросы и удаляет. Ноль — ничего.
    /// </remarks>
    [Game]
    public sealed class MobStatusSelfRequestComponent : IComponent
    {
        public ushort ApplyStatusId;
        public ushort DispelStatusId;
    }

    /// <summary>Вылечиться до полного — лагерное существо вернулось домой.</summary>
    /// <remarks>Тот же отложенный путь, что у <see cref="MobStatusSelfRequestComponent"/>.</remarks>
    [Game]
    public sealed class MobFullHealSelfRequestComponent : IComponent
    {
    }

    /// <summary>Начать свою атаку с этим курсом.</summary>
    /// <remarks>Исполняет и удаляет <c>StartRequestedMobAttacksSystem</c> в том же тике.</remarks>
    [Game]
    public sealed class MobAttackSelfRequestComponent : IComponent
    {
        public float Yaw;
    }

    /// <summary>Точка выстрела с упреждением; зрители направляют в неё лук той же формулой, что сервер.</summary>
    /// <remarks>
    /// Пишет только AimMobRangedAttacksSystem во время натяжения; после выпуска точка фиксирована.
    /// TargetNetworkId — сама цель: голова смотрит на неё, а не в точку упреждения с разбросом.
    /// </remarks>
    [Game, Replicated]
    public sealed class MobAimPointComponent : IComponent
    {
        public float3 Value;
        public uint TargetNetworkId;
    }
}
