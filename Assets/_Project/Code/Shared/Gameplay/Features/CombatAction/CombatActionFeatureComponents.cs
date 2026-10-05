using Entitas;
using Entitas.CodeGeneration.Attributes;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>По какой форме в бойца попадают — стоячей капсуле или лежачей вдоль корпуса.</summary>
    /// <remarks>
    /// У существа её ставит фабрика из вида, у игрока каждый тик пишет <c>ResolvePlayerHitboxesSystem</c> по позе
    /// (вода, планер). Зрителю едет репликатором: косметика попаданий и прицел клиента меряют ту же форму.
    /// Нет компонента — стоячая капсула формы движения.
    /// </remarks>
    [Game, Replicated]
    public sealed class BodyHitboxComponent : IComponent
    {
        public BodyHitbox Value;
    }

    /// <summary>Временно выбранное оружие до появления настоящего loadout.</summary>
    [Game, Replicated]
    public sealed class EquippedWeaponIdComponent : IComponent
    {
        public ushort Value;
    }

    /// <summary>Текущее действие и абсолютная граница его фазы.</summary>
    [Game, Replicated]
    public sealed class CombatActionStateComponent : IComponent
    {
        public CombatActionState Value;
    }

    /// <summary>Цель, которую таргетная способность запомнила на старте; ноль — цели нет.</summary>
    /// <remarks>
    /// Отдельным компонентом, а не полем <see cref="CombatActionStateComponent"/>: состояние
    /// действия создают и сервер, и клиент, и тесты, а цель нужна одной способности из девяти.
    /// </remarks>
    [Game]
    public sealed class CombatActionTargetComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Эту цель эта инструкция этого запуска действия уже задела.</summary>
    /// <remarks>
    /// Отдельная сущность, а не буфер в действии: инструкция «вся фаза» срабатывает каждый тик фазы,
    /// и без записи клинок бил бы одну цель столько раз, сколько тиков длится рез. Номер инструкции
    /// в записи — чтобы две такие инструкции одного действия не делили одну память.
    /// </remarks>
    [Game]
    public sealed class ActionHitRecordComponent : IComponent
    {
        public uint SourceNetworkId;
        public uint ActionInstanceId;
        public byte InstructionIndex;
        public uint TargetNetworkId;
    }

    /// <summary>Что случилось с исполнителем за идущий запуск действия: на это отвечают инструкции на событие.</summary>
    /// <remarks>
    /// Серверное состояние, а не часть снимка reconcile: шаг владельца его не читает и не пишет,
    /// события решает только сервер. Память от прошлого запуска читается как пустая
    /// (<see cref="ActionEventRecorder.MemoryOf"/>), поэтому снимать её в конце действия не нужно.
    /// </remarks>
    [Game]
    public sealed class ActionEventMemoryComponent : IComponent
    {
        public ActionEventMemory Value;
    }

    /// <summary>Последнее боевое намерение, ожидающее разрешённого окна действия.</summary>
    [Game]
    public sealed class CombatInputBufferComponent : IComponent
    {
        public uint ExpiresAtTick;
        public PlayerInputButtons Buttons;
        public float LockedYaw;
    }
}
