using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using FishNet.Object.Prediction;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net
{
    /// <summary>Полный снимок предсказываемого состояния игрока для server reconcile.</summary>
    /// <remarks>
    /// Снимок едет только владельцу. Поля боевого состояния уже в контракте, хотя до их
    /// ECS-компонентов шаг 2 ещё не дошёл: это не даёт следующей фиче незаметно оставить
    /// состояние на клиенте при откате. Векторы и кватернион вручную сериализуются рядом.
    /// </remarks>
    public struct PlayerReconcileSnapshot : IReconcileData
    {
        public uint Tick;

        public float3 Position;

        public float3 Velocity;

        public bool IsGrounded;

        public float Yaw;

        public uint CombatModeUntilTick;

        public ushort EquippedWeaponId;

        public ushort ActionId;

        public byte ActionPhaseIndex;

        public uint ActionPhaseStartedAtTick;

        public uint ActionPhaseEndsAtTick;

        public uint ActionStartedAtTick;

        public uint ActionInstanceId;

        public byte ComboIndex;

        public uint ComboGraceUntilTick;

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

        public float AbilityResource;

        public uint AbilityOneReadyAtTick;

        public uint AbilityTwoReadyAtTick;

        public uint AbilityThreeReadyAtTick;

        public uint AbilityResourceRegenBlockedUntilTick;

        public byte PredictedStatusCount;

        public float MoveSpeed;

        public float3 PendingImpulse;

        public PlayerReconcileSnapshot(uint tick, PlayerSimulationState state)
        {
            Tick = tick;
            Position = state.Movement.Position;
            Velocity = state.Movement.Velocity;
            IsGrounded = state.Movement.IsGrounded;
            Yaw = state.Movement.Yaw;
            CombatModeUntilTick = state.CombatModeUntilTick;
            EquippedWeaponId = state.EquippedWeaponId;
            ActionId = state.ActionId;
            ActionPhaseIndex = state.ActionPhaseIndex;
            ActionPhaseStartedAtTick = state.ActionPhaseStartedAtTick;
            ActionPhaseEndsAtTick = state.ActionPhaseEndsAtTick;
            ActionStartedAtTick = state.ActionStartedAtTick;
            ActionInstanceId = state.ActionInstanceId;
            ComboIndex = state.ComboIndex;
            ComboGraceUntilTick = state.ComboGraceUntilTick;
            LockedYaw = state.LockedYaw;
            ActionClaimedTick = state.ActionClaimedTick;
            ActionRequestId = state.ActionRequestId;
            BufferedInputUntilTick = state.BufferedInputUntilTick;
            BufferedButtons = state.BufferedButtons;
            BufferedActionYaw = state.BufferedActionYaw;
            Stamina = state.Stamina;
            StaminaRegenBlockedUntilTick = state.StaminaRegenBlockedUntilTick;
            DodgeIFramesUntilTick = state.DodgeIFramesUntilTick;
            HealthCurrent = state.HealthCurrent;
            HealthMax = state.HealthMax;
            LastDamagedTick = state.LastDamagedTick;
            DeathTick = state.DeathTick;
            RespawnAtTick = state.RespawnAtTick;
            SpawnProtectionUntilTick = state.SpawnProtectionUntilTick;
            IsDead = state.IsDead;
            AbilityResource = state.AbilityResource;
            AbilityOneReadyAtTick = state.AbilityOneReadyAtTick;
            AbilityTwoReadyAtTick = state.AbilityTwoReadyAtTick;
            AbilityThreeReadyAtTick = state.AbilityThreeReadyAtTick;
            AbilityResourceRegenBlockedUntilTick = state.AbilityResourceRegenBlockedUntilTick;
            PredictedStatusCount = state.PredictedStatusCount;
            MoveSpeed = state.MoveSpeed;
            PendingImpulse = state.PendingImpulse;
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
                    IsJumpRequested = false
                },
                CombatModeUntilTick = CombatModeUntilTick,
                EquippedWeaponId = EquippedWeaponId,
                ActionId = ActionId,
                ActionPhaseIndex = ActionPhaseIndex,
                ActionPhaseStartedAtTick = ActionPhaseStartedAtTick,
                ActionPhaseEndsAtTick = ActionPhaseEndsAtTick,
                ActionStartedAtTick = ActionStartedAtTick,
                ActionInstanceId = ActionInstanceId,
                ComboIndex = ComboIndex,
                ComboGraceUntilTick = ComboGraceUntilTick,
                LockedYaw = LockedYaw,
                ActionClaimedTick = ActionClaimedTick,
                ActionRequestId = ActionRequestId,
                BufferedInputUntilTick = BufferedInputUntilTick,
                BufferedButtons = BufferedButtons,
                BufferedActionYaw = BufferedActionYaw,
                Stamina = Stamina,
                StaminaRegenBlockedUntilTick = StaminaRegenBlockedUntilTick,
                DodgeIFramesUntilTick = DodgeIFramesUntilTick,
                HealthCurrent = HealthCurrent,
                HealthMax = HealthMax,
                LastDamagedTick = LastDamagedTick,
                DeathTick = DeathTick,
                RespawnAtTick = RespawnAtTick,
                SpawnProtectionUntilTick = SpawnProtectionUntilTick,
                IsDead = IsDead,
                AbilityResource = AbilityResource,
                AbilityOneReadyAtTick = AbilityOneReadyAtTick,
                AbilityTwoReadyAtTick = AbilityTwoReadyAtTick,
                AbilityThreeReadyAtTick = AbilityThreeReadyAtTick,
                AbilityResourceRegenBlockedUntilTick = AbilityResourceRegenBlockedUntilTick,
                PredictedStatusCount = PredictedStatusCount,
                MoveSpeed = MoveSpeed,
                PendingImpulse = PendingImpulse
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
