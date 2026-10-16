using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    /// <summary>Полное состояние предсказываемого игрока на границе тика — снимок для повторного расчёта.</summary>
    public struct PlayerSimulationState
    {
        public MovementState Movement;

        public uint CombatModeUntilTick;

        public ushort EquippedWeaponId;

        public CombatActionState Action;

        /// <summary>Кто стоял под перекрестием в тик старта таргетной способности; ноль — никто.</summary>
        public uint ActionTargetNetworkId;

        public uint BufferedInputUntilTick;

        public PlayerInputButtons BufferedButtons;

        public float BufferedActionYaw;

        public float Stamina;

        public uint StaminaRegenBlockedUntilTick;

        public float HealthCurrent;

        public float HealthMax;

        public uint LastDamagedTick;

        public uint DeathTick;

        public uint RespawnAtTick;

        public bool IsDead;

        public byte AbilityOneCharges;

        public byte AbilityTwoCharges;

        public byte AbilityThreeCharges;

        public uint AbilityOneReadyAtTick;

        public uint AbilityTwoReadyAtTick;

        public uint AbilityThreeReadyAtTick;

        /// <summary>Сами статусы считает сервер; владелец чувствует их через <see cref="MoveSpeed"/> и здоровье.</summary>
        public byte PredictedStatusCount;

        public float MoveSpeed;

        /// <summary>Доля скорости бега в воде.</summary>
        public float SwimSpeedShare;

        public float3 PendingImpulse;

        /// <summary>Лазание и подтягивание: на стене тело двигает не бег, а <see cref="PlayerClimbing"/>.</summary>
        public ClimbState Climb;

        /// <summary>Планер: раскрытый, он двигает тело вместо бега (<see cref="PlayerGliding"/>).</summary>
        public GlideState Glide;
    }
}
