using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using FishNet.Object.Prediction;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net
{
    /// <summary>Полный снимок предсказываемого состояния игрока для server reconcile.</summary>
    /// <remarks>
    /// Едет только владельцу. Поле, которого нет в компонентах сущности, здесь бесполезно:
    /// мост собирает состояние из компонентов каждый тик (<see cref="PlayerEntityStateCopier"/>).
    /// </remarks>
    public struct PlayerReconcileSnapshot : IReconcileData
    {
        public uint Tick;

        public float3 Position;

        public float3 Velocity;

        public bool IsGrounded;

        public bool IsSwimming;

        public float3 StepUpDirection;

        public float Yaw;

        public uint CombatModeUntilTick;

        public ushort EquippedWeaponId;

        public CombatActionState Action;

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

        public byte PredictedStatusCount;

        public float MoveSpeed;

        public float SwimSpeedShare;

        public float3 PendingImpulse;

        public ClimbState Climb;

        public GlideState Glide;

        public PlayerReconcileSnapshot(uint tick, PlayerSimulationState state)
        {
            Tick = tick;
            Position = state.Movement.Position;
            Velocity = state.Movement.Velocity;
            IsGrounded = state.Movement.IsGrounded;
            IsSwimming = state.Movement.IsSwimming;
            StepUpDirection = state.Movement.StepUpDirection;
            Yaw = state.Movement.Yaw;
            CombatModeUntilTick = state.CombatModeUntilTick;
            EquippedWeaponId = state.EquippedWeaponId;
            Action = state.Action;
            ActionTargetNetworkId = state.ActionTargetNetworkId;
            BufferedInputUntilTick = state.BufferedInputUntilTick;
            BufferedButtons = state.BufferedButtons;
            BufferedActionYaw = state.BufferedActionYaw;
            Stamina = state.Stamina;
            StaminaRegenBlockedUntilTick = state.StaminaRegenBlockedUntilTick;
            HealthCurrent = state.HealthCurrent;
            HealthMax = state.HealthMax;
            LastDamagedTick = state.LastDamagedTick;
            DeathTick = state.DeathTick;
            RespawnAtTick = state.RespawnAtTick;
            IsDead = state.IsDead;
            AbilityOneCharges = state.AbilityOneCharges;
            AbilityTwoCharges = state.AbilityTwoCharges;
            AbilityThreeCharges = state.AbilityThreeCharges;
            AbilityOneReadyAtTick = state.AbilityOneReadyAtTick;
            AbilityTwoReadyAtTick = state.AbilityTwoReadyAtTick;
            AbilityThreeReadyAtTick = state.AbilityThreeReadyAtTick;
            PredictedStatusCount = state.PredictedStatusCount;
            MoveSpeed = state.MoveSpeed;
            SwimSpeedShare = state.SwimSpeedShare;
            PendingImpulse = state.PendingImpulse;
            Climb = state.Climb;
            Glide = state.Glide;
        }

        /// <summary>Восстанавливает ровно то состояние, от которого считается следующий тик.</summary>
        public PlayerSimulationState ToState()
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = Position,
                    Velocity = Velocity,
                    Direction = float3.zero,
                    Rotation = quaternion.RotateY(Yaw),
                    Yaw = Yaw,
                    IsGrounded = IsGrounded,
                    IsSwimming = IsSwimming,
                    StepUpDirection = StepUpDirection,
                    IsJumpRequested = false
                },
                CombatModeUntilTick = CombatModeUntilTick,
                EquippedWeaponId = EquippedWeaponId,
                Action = Action,
                ActionTargetNetworkId = ActionTargetNetworkId,
                BufferedInputUntilTick = BufferedInputUntilTick,
                BufferedButtons = BufferedButtons,
                BufferedActionYaw = BufferedActionYaw,
                Stamina = Stamina,
                StaminaRegenBlockedUntilTick = StaminaRegenBlockedUntilTick,
                HealthCurrent = HealthCurrent,
                HealthMax = HealthMax,
                LastDamagedTick = LastDamagedTick,
                DeathTick = DeathTick,
                RespawnAtTick = RespawnAtTick,
                IsDead = IsDead,
                AbilityOneCharges = AbilityOneCharges,
                AbilityTwoCharges = AbilityTwoCharges,
                AbilityThreeCharges = AbilityThreeCharges,
                AbilityOneReadyAtTick = AbilityOneReadyAtTick,
                AbilityTwoReadyAtTick = AbilityTwoReadyAtTick,
                AbilityThreeReadyAtTick = AbilityThreeReadyAtTick,
                PredictedStatusCount = PredictedStatusCount,
                MoveSpeed = MoveSpeed,
                SwimSpeedShare = SwimSpeedShare,
                PendingImpulse = PendingImpulse,
                Climb = Climb,
                Glide = Glide
            };
        }

        public uint GetTick()
        {
            return Tick;
        }

        public void SetTick(uint value)
        {
            Tick = value;
        }

        /// <summary>Освобождать нечего: внутри только числа.</summary>
        public void Dispose()
        {
        }
    }
}
