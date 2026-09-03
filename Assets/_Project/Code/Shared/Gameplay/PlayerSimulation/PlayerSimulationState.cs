using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    /// <summary>Полное локальное состояние одного предсказываемого игрока на границе тика.</summary>
    /// <remarks>
    /// Пока M5 переносит сюда существующее движение, боевые поля остаются нулевыми.
    /// Следующие шаги сделают их хозяином компонентов action, stamina и statuses. Тип не
    /// хранится в ECS и не содержит ссылочных коллекций: мост передаёт его чистому шагу и
    /// получает новый снимок, пригодный для повторного расчёта.
    /// </remarks>
    public struct PlayerSimulationState
    {
        public MovementState Movement;

        public uint CombatModeUntilTick;

        public ushort EquippedWeaponId;

        public ushort ActionId;

        public byte ActionPhaseIndex;

        public uint ActionPhaseStartedAtTick;

        public uint ActionPhaseEndsAtTick;

        public uint ActionStartedAtTick;

        public uint ActionInstanceId;

        public byte ComboIndex;

        public float LockedYaw;

        public uint ActionClaimedTick;

        public ushort ActionRequestId;

        public uint BufferedInputUntilTick;

        public PlayerInputButtons BufferedButtons;

        public float BufferedActionYaw;

        public float Stamina;

        public uint StaminaRegenBlockedUntilTick;

        public uint DodgeIFramesUntilTick;

        public float HealthCurrent;

        public float HealthMax;

        public uint LastDamagedTick;

        public uint DeathTick;

        public uint RespawnAtTick;

        public uint SpawnProtectionUntilTick;

        public bool IsDead;

        /// <summary>Накопленные заряды слотов. Ресурса у способностей нет — только заряды и откат.</summary>
        public byte AbilityOneCharges;

        public byte AbilityTwoCharges;

        public byte AbilityThreeCharges;

        /// <summary>Тик, на котором в слот вернётся очередной заряд.</summary>
        public uint AbilityOneReadyAtTick;

        public uint AbilityTwoReadyAtTick;

        public uint AbilityThreeReadyAtTick;

        /// <summary>Сколько статусов висит на владельце: сами статусы считает сервер.</summary>
        /// <remarks>
        /// Владелец предсказывает действия, ресурсы и движение, а набор статусов приходит
        /// от сервера целиком: копировать восемь слотов в каждый снимок дороже, чем стоит
        /// точность, которую это даёт. Влияние статуса владелец всё равно чувствует —
        /// через <see cref="MoveSpeed"/> и здоровье, которые в снимок входят.
        /// </remarks>
        public byte PredictedStatusCount;

        /// <summary>Пересчитанная скорость движения: единственный владелец числа — статы.</summary>
        public float MoveSpeed;

        /// <summary>Толчки, накопленные эффектами к началу тика.</summary>
        public float3 PendingImpulse;
    }
}
