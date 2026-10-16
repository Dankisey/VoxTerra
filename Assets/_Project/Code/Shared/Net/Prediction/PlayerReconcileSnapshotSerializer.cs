using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Input;
using FishNet.CodeGenerating;
using FishNet.Serializing;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net.Prediction
{
    /// <remarks>Компаратор ручной по той же причине, что у <see cref="InputCommandSerializer"/>.</remarks>
    public static class PlayerReconcileSnapshotSerializer
    {
        [CustomComparer]
        public static bool ComparePlayerReconcileSnapshot(PlayerReconcileSnapshot left, PlayerReconcileSnapshot right)
        {
            return left.Tick == right.Tick
                && left.Position.x == right.Position.x
                && left.Position.y == right.Position.y
                && left.Position.z == right.Position.z
                && left.Velocity.x == right.Velocity.x
                && left.Velocity.y == right.Velocity.y
                && left.Velocity.z == right.Velocity.z
                && left.IsGrounded == right.IsGrounded
                && left.IsSwimming == right.IsSwimming
                && left.StepUpDirection.Equals(right.StepUpDirection)
                && left.Yaw == right.Yaw
                && left.CombatModeUntilTick == right.CombatModeUntilTick
                && left.EquippedWeaponId == right.EquippedWeaponId
                && AreEqual(left.Action, right.Action)
                && left.ActionTargetNetworkId == right.ActionTargetNetworkId
                && left.BufferedInputUntilTick == right.BufferedInputUntilTick
                && left.BufferedButtons == right.BufferedButtons
                && left.BufferedActionYaw == right.BufferedActionYaw
                && left.Stamina == right.Stamina
                && left.StaminaRegenBlockedUntilTick == right.StaminaRegenBlockedUntilTick
                && left.HealthCurrent == right.HealthCurrent
                && left.HealthMax == right.HealthMax
                && left.LastDamagedTick == right.LastDamagedTick
                && left.DeathTick == right.DeathTick
                && left.RespawnAtTick == right.RespawnAtTick
                && left.IsDead == right.IsDead
                && left.AbilityOneCharges == right.AbilityOneCharges
                && left.AbilityTwoCharges == right.AbilityTwoCharges
                && left.AbilityThreeCharges == right.AbilityThreeCharges
                && left.AbilityOneReadyAtTick == right.AbilityOneReadyAtTick
                && left.AbilityTwoReadyAtTick == right.AbilityTwoReadyAtTick
                && left.AbilityThreeReadyAtTick == right.AbilityThreeReadyAtTick
                && left.PredictedStatusCount == right.PredictedStatusCount
                && left.MoveSpeed == right.MoveSpeed
                && left.SwimSpeedShare == right.SwimSpeedShare
                && left.PendingImpulse.x == right.PendingImpulse.x
                && left.PendingImpulse.y == right.PendingImpulse.y
                && left.PendingImpulse.z == right.PendingImpulse.z
                && AreEqual(left.Climb, right.Climb)
                && AreEqual(left.Glide, right.Glide);
        }

        public static void WritePlayerReconcileSnapshot(this Writer writer, PlayerReconcileSnapshot value)
        {
            writer.WriteUInt32(value.Tick);
            writer.WriteSingle(value.Position.x);
            writer.WriteSingle(value.Position.y);
            writer.WriteSingle(value.Position.z);
            writer.WriteSingle(value.Velocity.x);
            writer.WriteSingle(value.Velocity.y);
            writer.WriteSingle(value.Velocity.z);
            writer.WriteBoolean(value.IsGrounded);
            writer.WriteBoolean(value.IsSwimming);
            WriteFloat3(writer, value.StepUpDirection);
            writer.WriteSingle(value.Yaw);
            writer.WriteUInt32(value.CombatModeUntilTick);
            writer.WriteUInt16(value.EquippedWeaponId);
            WriteAction(writer, value.Action);
            writer.WriteUInt32(value.ActionTargetNetworkId);
            writer.WriteUInt32(value.BufferedInputUntilTick);
            writer.WriteUInt8Unpacked((byte)value.BufferedButtons);
            writer.WriteSingle(value.BufferedActionYaw);
            writer.WriteSingle(value.Stamina);
            writer.WriteUInt32(value.StaminaRegenBlockedUntilTick);
            writer.WriteSingle(value.HealthCurrent);
            writer.WriteSingle(value.HealthMax);
            writer.WriteUInt32(value.LastDamagedTick);
            writer.WriteUInt32(value.DeathTick);
            writer.WriteUInt32(value.RespawnAtTick);
            writer.WriteBoolean(value.IsDead);
            writer.WriteUInt8Unpacked(value.AbilityOneCharges);
            writer.WriteUInt8Unpacked(value.AbilityTwoCharges);
            writer.WriteUInt8Unpacked(value.AbilityThreeCharges);
            writer.WriteUInt32(value.AbilityOneReadyAtTick);
            writer.WriteUInt32(value.AbilityTwoReadyAtTick);
            writer.WriteUInt32(value.AbilityThreeReadyAtTick);
            writer.WriteUInt8Unpacked(value.PredictedStatusCount);
            writer.WriteSingle(value.MoveSpeed);
            writer.WriteSingle(value.SwimSpeedShare);
            writer.WriteSingle(value.PendingImpulse.x);
            writer.WriteSingle(value.PendingImpulse.y);
            writer.WriteSingle(value.PendingImpulse.z);
            WriteClimb(writer, value.Climb);
            WriteGlide(writer, value.Glide);
        }

        public static PlayerReconcileSnapshot ReadPlayerReconcileSnapshot(this Reader reader)
        {
            return new PlayerReconcileSnapshot
            {
                Tick = reader.ReadUInt32(),
                Position = new float3(
                    reader.ReadSingle(),
                    reader.ReadSingle(),
                    reader.ReadSingle()
                ),
                Velocity = new float3(
                    reader.ReadSingle(),
                    reader.ReadSingle(),
                    reader.ReadSingle()
                ),
                IsGrounded = reader.ReadBoolean(),
                IsSwimming = reader.ReadBoolean(),
                StepUpDirection = ReadFloat3(reader),
                Yaw = reader.ReadSingle(),
                CombatModeUntilTick = reader.ReadUInt32(),
                EquippedWeaponId = reader.ReadUInt16(),
                Action = ReadAction(reader),
                ActionTargetNetworkId = reader.ReadUInt32(),
                BufferedInputUntilTick = reader.ReadUInt32(),
                BufferedButtons = (PlayerInputButtons)reader.ReadUInt8Unpacked(),
                BufferedActionYaw = reader.ReadSingle(),
                Stamina = reader.ReadSingle(),
                StaminaRegenBlockedUntilTick = reader.ReadUInt32(),
                HealthCurrent = reader.ReadSingle(),
                HealthMax = reader.ReadSingle(),
                LastDamagedTick = reader.ReadUInt32(),
                DeathTick = reader.ReadUInt32(),
                RespawnAtTick = reader.ReadUInt32(),
                IsDead = reader.ReadBoolean(),
                AbilityOneCharges = reader.ReadUInt8Unpacked(),
                AbilityTwoCharges = reader.ReadUInt8Unpacked(),
                AbilityThreeCharges = reader.ReadUInt8Unpacked(),
                AbilityOneReadyAtTick = reader.ReadUInt32(),
                AbilityTwoReadyAtTick = reader.ReadUInt32(),
                AbilityThreeReadyAtTick = reader.ReadUInt32(),
                PredictedStatusCount = reader.ReadUInt8Unpacked(),
                MoveSpeed = reader.ReadSingle(),
                SwimSpeedShare = reader.ReadSingle(),
                PendingImpulse = new float3(
                    reader.ReadSingle(),
                    reader.ReadSingle(),
                    reader.ReadSingle()
                ),
                Climb = ReadClimb(reader),
                Glide = ReadGlide(reader)
            };
        }

        /// <remarks>Не расширения: иначе FishNet примет их за сериализатор типа и начнёт звать сам.</remarks>
        private static bool AreEqual(CombatActionState left, CombatActionState right)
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

        private static bool AreEqual(ClimbState left, ClimbState right)
        {
            return left.Mode == right.Mode
                && left.Wall == right.Wall
                && left.FromWall == right.FromWall
                && left.HasReleasedJump == right.HasReleasedJump
                && left.GrabBlockedUntilTick == right.GrabBlockedUntilTick
                && left.TransitionProgress.Equals(right.TransitionProgress)
                && left.TransitionFrom.Equals(right.TransitionFrom)
                && left.TransitionVia.Equals(right.TransitionVia)
                && left.TransitionTo.Equals(right.TransitionTo);
        }

        private static void WriteClimb(Writer writer, ClimbState climb)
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

        private static ClimbState ReadClimb(Reader reader)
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

        private static bool AreEqual(GlideState left, GlideState right)
        {
            return left.IsOpen == right.IsOpen
                && left.HasReleasedJump == right.HasReleasedJump
                && left.JumpHeldTicks == right.JumpHeldTicks
                && left.IsJumpLocked == right.IsJumpLocked
                && left.IsStalled == right.IsStalled
                && left.Pitch.Equals(right.Pitch)
                && left.Bank.Equals(right.Bank)
                && left.Speed.Equals(right.Speed)
                && left.Lift.Equals(right.Lift);
        }

        private static void WriteGlide(Writer writer, GlideState glide)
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

        private static GlideState ReadGlide(Reader reader)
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

        private static void WriteFloat3(Writer writer, float3 value)
        {
            writer.WriteSingle(value.x);
            writer.WriteSingle(value.y);
            writer.WriteSingle(value.z);
        }

        private static float3 ReadFloat3(Reader reader)
        {
            return new float3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        }

        private static void WriteAction(Writer writer, CombatActionState action)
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

        private static CombatActionState ReadAction(Reader reader)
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
    }
}
