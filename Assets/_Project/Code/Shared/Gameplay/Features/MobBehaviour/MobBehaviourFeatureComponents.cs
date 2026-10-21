using Entitas;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour
{
    /// <remarks><c>MobBrain.NOT_STARTED</c> — существо только появилось и ещё не входило в начальное состояние.</remarks>
    [Game]
    public sealed class MobBehaviourStateComponent : IComponent
    {
        public int StateIndex;
        public uint EnteredAtTick;
        public uint NextDecisionTick;
    }

    /// <summary>Фаза боя, выбранная графом; нулевая — начальная.</summary>
    [Game, Replicated]
    public sealed class MobCombatPhaseComponent : IComponent
    {
        public byte Value;
    }

    /// <summary>Сбросить фазу после завершения заказанного возвращением домой полного лечения.</summary>
    [Game]
    public sealed class MobCombatPhaseResetSelfRequestComponent : IComponent
    {
    }

    /// <summary>Когда строки таблицы атак вида снова доступны.</summary>
    [Game]
    public sealed class MobAttackCooldownsComponent : IComponent
    {
        public MobAttackCooldownBuffer Value;
    }

    /// <remarks>
    /// Нет компонента — врага нет. <c>IsProvoked</c> — враг не по фракции: он ударил существо или его стаю.
    /// </remarks>
    [Game]
    public sealed class MobTargetComponent : IComponent
    {
        public uint NetworkId;
        public float3 LastSeenPosition;
        public uint LastSeenTick;
        public bool IsProvoked;
    }

    /// <remarks>Нет компонента — не видит никого.</remarks>
    [Game]
    public sealed class MobSightComponent : IComponent
    {
        public uint NetworkId;
        public float3 Position;
    }

    /// <remarks>
    /// Последнее попадание для оповещения стаи; все нападавшие живут в <c>MobAttackers</c>.
    /// <c>IsProvoked</c> — ударил не враг по фракции, а нейтрал: удар делает его врагом.
    /// </remarks>
    [Game]
    public sealed class MobAttackedByComponent : IComponent
    {
        public uint NetworkId;
        public float3 Position;
        public uint Tick;
        public bool IsProvoked;
    }

    /// <summary>Все прямые нападавшие после последнего полного лечения.</summary>
    [Game]
    public sealed class MobAttackersComponent : IComponent
    {
        public MobAttackerMemory[] Value;
        public uint ClearedAtTick;
    }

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
    [Game]
    public sealed class MobIgnoredTargetComponent : IComponent
    {
        public uint NetworkId;
        public uint UntilTick;
    }

    /// <summary>Стрелку мешает свой: ко всем точкам на теле цели на линии огня стоит не-враг.</summary>
    /// <remarks>
    /// <c>StepAside</c> — единичное направление по земле прочь от мешающего: туда стрелок шагает.
    /// Нет компонента — линия открыта или закрыта только блоками.
    /// </remarks>
    [Game]
    public sealed class MobShotBlockedComponent : IComponent
    {
        public float3 StepAside;
    }

    /// <remarks>
    /// Нет компонента — стоит. <c>IsStraight</c> — бег прямо на точку сразу полной долей, без пути, разгона
    /// и торможения (рывок действия): стена его останавливает, а не уводит в обход.
    /// </remarks>
    [Game]
    public sealed class MobMoveGoalComponent : IComponent
    {
        public float3 Point;
        public float SpeedShare;
        public float StopDistance;
        public bool IsStraight;
    }

    /// <summary>Куда существо смотрит независимо от направления своего шага.</summary>
    [Game]
    public sealed class MobLookGoalComponent : IComponent
    {
        public float3 Point;
        public bool WhileMoving;
    }

    /// <summary>Существо дошло до точки, куда шло, или ближе подойти нельзя.</summary>
    [Game]
    public sealed class MobArrivedComponent : IComponent
    {
    }

    /// <summary>У существа есть враг: зрители показывают оружие наготове, а не в спокойной носке.</summary>
    [Game, Replicated]
    public sealed class MobAlertComponent : IComponent
    {
    }

    /// <summary>Наложить на себя или снять свой статус — например, неуязвимость на дороге домой.</summary>
    /// <remarks>
    /// Переживает очистку: поведение решает после статусов и здоровья, и в обычные запросы его переводит
    /// <c>RequestMobStatusesAndHealsSystem</c> следующего тика. Ноль — ничего.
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

    /// <summary>Начать атаку строкой <c>Index</c> таблицы вида с курсом <c>Yaw</c>.</summary>
    [Game]
    public sealed class MobAttackSelfRequestComponent : IComponent
    {
        public float Yaw;
        public byte Index;
    }

    /// <summary>Точка выстрела с упреждением; зрители направляют в неё лук той же формулой, что сервер.</summary>
    /// <remarks>TargetNetworkId — сама цель: голова смотрит на неё, а не в точку упреждения с разбросом.</remarks>
    [Game, Replicated]
    public sealed class MobAimPointComponent : IComponent
    {
        public float3 Value;
        public uint TargetNetworkId;
    }
}
