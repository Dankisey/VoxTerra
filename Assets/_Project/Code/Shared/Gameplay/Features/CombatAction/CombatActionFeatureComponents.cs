using Entitas;
using Entitas.CodeGeneration.Attributes;
using _Project.Code.Shared.Net;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>Временно выбранное оружие до появления настоящего loadout.</summary>
    [Game]
    public sealed class EquippedWeaponIdComponent : IComponent
    {
        public ushort Value;
    }

    /// <summary>Текущее действие и абсолютная граница его фазы.</summary>
    [Game]
    public sealed class CombatActionStateComponent : IComponent
    {
        public ushort ActionId;
        public byte PhaseIndex;
        public uint PhaseStartedAtTick;
        public uint PhaseEndsAtTick;
        public uint ActionStartedAtTick;
        public uint ActionInstanceId;
        public byte ComboIndex;
        public float LockedYaw;
        public uint ClaimedTick;
        public ushort RequestId;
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

    /// <summary>Последнее боевое намерение, ожидающее разрешённого окна действия.</summary>
    [Game]
    public sealed class CombatInputBufferComponent : IComponent
    {
        public uint ExpiresAtTick;
        public PlayerInputButtons Buttons;
        public float LockedYaw;
    }
}
