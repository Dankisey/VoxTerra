using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Stats;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using FishNet.CodeGenerating;
using FishNet.Serializing;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net.Prediction
{
    public static class PlayerReconcileSnapshotSerializer
    {
        [CustomComparer]
        public static bool ComparePlayerReconcileSnapshot(PlayerReconcileSnapshot left, PlayerReconcileSnapshot right)
        {
            return default(SnapshotCodec).Compare(left, right);
        }

        public static void WritePlayerReconcileSnapshot(this Writer writer, PlayerReconcileSnapshot value)
        {
            default(SnapshotCodec).Write(writer, value);
        }

        public static PlayerReconcileSnapshot ReadPlayerReconcileSnapshot(this Reader reader)
        {
            return default(SnapshotCodec).Read(reader);
        }

        private readonly struct SnapshotCodec
        {
            public bool Compare(PlayerReconcileSnapshot left, PlayerReconcileSnapshot right)
            {
                return left.Tick == right.Tick && AreEqual(left.State, right.State);
        }

        public void Write(Writer writer, PlayerReconcileSnapshot value)
        {
            writer.WriteUInt32(value.Tick);
            WriteState(writer, value.State);
        }

        public PlayerReconcileSnapshot Read(Reader reader)
        {
            uint tick = reader.ReadUInt32();
            PlayerSimulationState state = ReadState(reader);

            return new PlayerReconcileSnapshot(tick, state);
        }

        private bool AreEqual(PlayerSimulationState left, PlayerSimulationState right)
        {
            return AreEqual(left.Movement, right.Movement)
                && AreEqual(left.Stats, right.Stats)
                && AreEqual(left.Climb, right.Climb)
                && AreEqual(left.Glide, right.Glide)
                && left.CombatModeUntilTick == right.CombatModeUntilTick
                && AreEqual(left.Combat, right.Combat)
                && AreEqual(left.Stamina, right.Stamina)
                && AreEqual(left.Health, right.Health)
                && AreEqual(left.Abilities, right.Abilities);
        }

        private void WriteState(Writer writer, PlayerSimulationState state)
        {
            WriteMovement(writer, state.Movement);
            WriteStats(writer, state.Stats);
            WriteClimb(writer, state.Climb);
            WriteGlide(writer, state.Glide);
            writer.WriteUInt32(state.CombatModeUntilTick);
            WriteCombat(writer, state.Combat);
            WriteStamina(writer, state.Stamina);
            WriteHealth(writer, state.Health);
            WriteAbilities(writer, state.Abilities);
        }

        private PlayerSimulationState ReadState(Reader reader)
        {
            return new PlayerSimulationState
            {
                Movement = ReadMovement(reader),
                Stats = ReadStats(reader),
                Climb = ReadClimb(reader),
                Glide = ReadGlide(reader),
                CombatModeUntilTick = reader.ReadUInt32(),
                Combat = ReadCombat(reader),
                Stamina = ReadStamina(reader),
                Health = ReadHealth(reader),
                Abilities = ReadAbilities(reader)
            };
        }

        private bool AreEqual(MovementState left, MovementState right)
        {
            return AreEqual(left.Position, right.Position)
                && AreEqual(left.Velocity, right.Velocity)
                && left.Yaw == right.Yaw
                && left.IsGrounded == right.IsGrounded
                && left.IsSwimming == right.IsSwimming
                && AreEqual(left.StepUpDirection, right.StepUpDirection)
                && AreEqual(left.PendingImpulse, right.PendingImpulse);
        }

        private void WriteMovement(Writer writer, MovementState movement)
        {
            WriteFloat3(writer, movement.Position);
            WriteFloat3(writer, movement.Velocity);
            writer.WriteSingle(movement.Yaw);
            writer.WriteBoolean(movement.IsGrounded);
            writer.WriteBoolean(movement.IsSwimming);
            WriteFloat3(writer, movement.StepUpDirection);
            WriteFloat3(writer, movement.PendingImpulse);
        }

        private MovementState ReadMovement(Reader reader)
        {
            return new MovementState
            {
                Position = ReadFloat3(reader),
                Velocity = ReadFloat3(reader),
                Yaw = reader.ReadSingle(),
                IsGrounded = reader.ReadBoolean(),
                IsSwimming = reader.ReadBoolean(),
                StepUpDirection = ReadFloat3(reader),
                PendingImpulse = ReadFloat3(reader)
            };
        }

        private bool AreEqual(MovementStats left, MovementStats right)
        {
            return left.MoveSpeed == right.MoveSpeed
                && left.SwimSpeedShare == right.SwimSpeedShare;
        }

        private void WriteStats(Writer writer, MovementStats stats)
        {
            writer.WriteSingle(stats.MoveSpeed);
            writer.WriteSingle(stats.SwimSpeedShare);
        }

        private MovementStats ReadStats(Reader reader)
        {
            return new MovementStats
            {
                MoveSpeed = reader.ReadSingle(),
                SwimSpeedShare = reader.ReadSingle()
            };
        }

        private bool AreEqual(ClimbState left, ClimbState right)
        {
            return left.Mode == right.Mode
                && left.Wall == right.Wall
                && left.FromWall == right.FromWall
                && left.HasReleasedJump == right.HasReleasedJump
                && left.GrabBlockedUntilTick == right.GrabBlockedUntilTick
                && left.TransitionProgress == right.TransitionProgress
                && AreEqual(left.TransitionFrom, right.TransitionFrom)
                && AreEqual(left.TransitionVia, right.TransitionVia)
                && AreEqual(left.TransitionTo, right.TransitionTo);
        }

        private void WriteClimb(Writer writer, ClimbState climb)
        {
            writer.WriteUInt8Unpacked((byte)climb.Mode);
            writer.WriteUInt8Unpacked((byte)climb.Wall);
            writer.WriteUInt8Unpacked((byte)climb.FromWall);
            writer.WriteBoolean(climb.HasReleasedJump);
            writer.WriteUInt32(climb.GrabBlockedUntilTick);
            writer.WriteSingle(climb.TransitionProgress);
            WriteFloat3(writer, climb.TransitionFrom);
            WriteFloat3(writer, climb.TransitionVia);
            WriteFloat3(writer, climb.TransitionTo);
        }

        private ClimbState ReadClimb(Reader reader)
        {
            return new ClimbState
            {
                Mode = (ClimbMode)reader.ReadUInt8Unpacked(),
                Wall = (ClimbWallSide)reader.ReadUInt8Unpacked(),
                FromWall = (ClimbWallSide)reader.ReadUInt8Unpacked(),
                HasReleasedJump = reader.ReadBoolean(),
                GrabBlockedUntilTick = reader.ReadUInt32(),
                TransitionProgress = reader.ReadSingle(),
                TransitionFrom = ReadFloat3(reader),
                TransitionVia = ReadFloat3(reader),
                TransitionTo = ReadFloat3(reader)
            };
        }

        private bool AreEqual(GlideState left, GlideState right)
        {
            return left.IsOpen == right.IsOpen
                && left.HasReleasedJump == right.HasReleasedJump
                && left.JumpHeldTicks == right.JumpHeldTicks
                && left.IsJumpLocked == right.IsJumpLocked
                && left.IsStalled == right.IsStalled
                && left.Pitch == right.Pitch
                && left.Bank == right.Bank
                && left.Speed == right.Speed
                && left.Lift == right.Lift;
        }

        private void WriteGlide(Writer writer, GlideState glide)
        {
            writer.WriteBoolean(glide.IsOpen);
            writer.WriteBoolean(glide.HasReleasedJump);
            writer.WriteUInt8Unpacked(glide.JumpHeldTicks);
            writer.WriteBoolean(glide.IsJumpLocked);
            writer.WriteBoolean(glide.IsStalled);
            writer.WriteSingle(glide.Pitch);
            writer.WriteSingle(glide.Bank);
            writer.WriteSingle(glide.Speed);
            writer.WriteSingle(glide.Lift);
        }

        private GlideState ReadGlide(Reader reader)
        {
            return new GlideState
            {
                IsOpen = reader.ReadBoolean(),
                HasReleasedJump = reader.ReadBoolean(),
                JumpHeldTicks = reader.ReadUInt8Unpacked(),
                IsJumpLocked = reader.ReadBoolean(),
                IsStalled = reader.ReadBoolean(),
                Pitch = reader.ReadSingle(),
                Bank = reader.ReadSingle(),
                Speed = reader.ReadSingle(),
                Lift = reader.ReadSingle()
            };
        }

        private bool AreEqual(PlayerCombatState left, PlayerCombatState right)
        {
            return left.EquippedWeaponId == right.EquippedWeaponId
                && AreEqual(left.Action, right.Action)
                && left.ActionTargetNetworkId == right.ActionTargetNetworkId
                && left.BufferedInputUntilTick == right.BufferedInputUntilTick
                && left.BufferedButtons == right.BufferedButtons
                && left.BufferedActionYaw == right.BufferedActionYaw;
        }

        private void WriteCombat(Writer writer, PlayerCombatState combat)
        {
            writer.WriteUInt16(combat.EquippedWeaponId);
            WriteAction(writer, combat.Action);
            writer.WriteUInt32(combat.ActionTargetNetworkId);
            writer.WriteUInt32(combat.BufferedInputUntilTick);
            writer.WriteUInt8Unpacked((byte)combat.BufferedButtons);
            writer.WriteSingle(combat.BufferedActionYaw);
        }

        private PlayerCombatState ReadCombat(Reader reader)
        {
            return new PlayerCombatState
            {
                EquippedWeaponId = reader.ReadUInt16(),
                Action = ReadAction(reader),
                ActionTargetNetworkId = reader.ReadUInt32(),
                BufferedInputUntilTick = reader.ReadUInt32(),
                BufferedButtons = (PlayerInputButtons)reader.ReadUInt8Unpacked(),
                BufferedActionYaw = reader.ReadSingle()
            };
        }

        private bool AreEqual(CombatActionState left, CombatActionState right)
        {
            return left.ActionId == right.ActionId
                && left.DefinitionId == right.DefinitionId
                && left.PhaseIndex == right.PhaseIndex
                && left.PhaseStartedAtTick == right.PhaseStartedAtTick
                && left.PhaseEndsAtTick == right.PhaseEndsAtTick
                && left.ActionStartedAtTick == right.ActionStartedAtTick
                && left.ReleasedAtTick == right.ReleasedAtTick
                && left.ActionInstanceId == right.ActionInstanceId
                && left.ComboIndex == right.ComboIndex
                && left.LockedYaw == right.LockedYaw
                && left.ClaimedTick == right.ClaimedTick
                && left.RequestId == right.RequestId;
        }

        private void WriteAction(Writer writer, CombatActionState action)
        {
            writer.WriteUInt16(action.ActionId);
            writer.WriteUInt16(action.DefinitionId);
            writer.WriteUInt8Unpacked(action.PhaseIndex);
            writer.WriteUInt32(action.PhaseStartedAtTick);
            writer.WriteUInt32(action.PhaseEndsAtTick);
            writer.WriteUInt32(action.ActionStartedAtTick);
            writer.WriteUInt32(action.ReleasedAtTick);
            writer.WriteUInt32(action.ActionInstanceId);
            writer.WriteUInt8Unpacked(action.ComboIndex);
            writer.WriteSingle(action.LockedYaw);
            writer.WriteUInt32(action.ClaimedTick);
            writer.WriteUInt16(action.RequestId);
        }

        private CombatActionState ReadAction(Reader reader)
        {
            return new CombatActionState
            {
                ActionId = reader.ReadUInt16(),
                DefinitionId = reader.ReadUInt16(),
                PhaseIndex = reader.ReadUInt8Unpacked(),
                PhaseStartedAtTick = reader.ReadUInt32(),
                PhaseEndsAtTick = reader.ReadUInt32(),
                ActionStartedAtTick = reader.ReadUInt32(),
                ReleasedAtTick = reader.ReadUInt32(),
                ActionInstanceId = reader.ReadUInt32(),
                ComboIndex = reader.ReadUInt8Unpacked(),
                LockedYaw = reader.ReadSingle(),
                ClaimedTick = reader.ReadUInt32(),
                RequestId = reader.ReadUInt16()
            };
        }

        private bool AreEqual(StaminaState left, StaminaState right)
        {
            return left.Current == right.Current
                && left.RegenBlockedUntilTick == right.RegenBlockedUntilTick;
        }

        private void WriteStamina(Writer writer, StaminaState stamina)
        {
            writer.WriteSingle(stamina.Current);
            writer.WriteUInt32(stamina.RegenBlockedUntilTick);
        }

        private StaminaState ReadStamina(Reader reader)
        {
            return new StaminaState
            {
                Current = reader.ReadSingle(),
                RegenBlockedUntilTick = reader.ReadUInt32()
            };
        }

        private bool AreEqual(HealthState left, HealthState right)
        {
            return left.Current == right.Current
                && left.Max == right.Max
                && left.LastDamagedTick == right.LastDamagedTick
                && left.DeathTick == right.DeathTick
                && left.RespawnAtTick == right.RespawnAtTick
                && left.IsDead == right.IsDead;
        }

        private void WriteHealth(Writer writer, HealthState health)
        {
            writer.WriteSingle(health.Current);
            writer.WriteSingle(health.Max);
            writer.WriteUInt32(health.LastDamagedTick);
            writer.WriteUInt32(health.DeathTick);
            writer.WriteUInt32(health.RespawnAtTick);
            writer.WriteBoolean(health.IsDead);
        }

        private HealthState ReadHealth(Reader reader)
        {
            return new HealthState
            {
                Current = reader.ReadSingle(),
                Max = reader.ReadSingle(),
                LastDamagedTick = reader.ReadUInt32(),
                DeathTick = reader.ReadUInt32(),
                RespawnAtTick = reader.ReadUInt32(),
                IsDead = reader.ReadBoolean()
            };
        }

        private bool AreEqual(AbilityCooldownState left, AbilityCooldownState right)
        {
            return left.SlotOneCharges == right.SlotOneCharges
                && left.SlotTwoCharges == right.SlotTwoCharges
                && left.SlotThreeCharges == right.SlotThreeCharges
                && left.SlotOneReadyAtTick == right.SlotOneReadyAtTick
                && left.SlotTwoReadyAtTick == right.SlotTwoReadyAtTick
                && left.SlotThreeReadyAtTick == right.SlotThreeReadyAtTick;
        }

        private void WriteAbilities(Writer writer, AbilityCooldownState abilities)
        {
            writer.WriteUInt8Unpacked(abilities.SlotOneCharges);
            writer.WriteUInt8Unpacked(abilities.SlotTwoCharges);
            writer.WriteUInt8Unpacked(abilities.SlotThreeCharges);
            writer.WriteUInt32(abilities.SlotOneReadyAtTick);
            writer.WriteUInt32(abilities.SlotTwoReadyAtTick);
            writer.WriteUInt32(abilities.SlotThreeReadyAtTick);
        }

        private AbilityCooldownState ReadAbilities(Reader reader)
        {
            return new AbilityCooldownState
            {
                SlotOneCharges = reader.ReadUInt8Unpacked(),
                SlotTwoCharges = reader.ReadUInt8Unpacked(),
                SlotThreeCharges = reader.ReadUInt8Unpacked(),
                SlotOneReadyAtTick = reader.ReadUInt32(),
                SlotTwoReadyAtTick = reader.ReadUInt32(),
                SlotThreeReadyAtTick = reader.ReadUInt32()
            };
        }

        private bool AreEqual(float3 left, float3 right)
        {
            return left.x == right.x
                && left.y == right.y
                && left.z == right.z;
        }

        private void WriteFloat3(Writer writer, float3 value)
        {
            writer.WriteSingle(value.x);
            writer.WriteSingle(value.y);
            writer.WriteSingle(value.z);
        }

        private float3 ReadFloat3(Reader reader)
        {
            return new float3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        }
    }
}
}
