using FishNet.CodeGenerating;
using FishNet.Serializing;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net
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
                && left.Yaw == right.Yaw
                && left.CombatModeUntilTick == right.CombatModeUntilTick
                && left.EquippedWeaponId == right.EquippedWeaponId
                && left.ActionId == right.ActionId
                && left.ActionPhaseIndex == right.ActionPhaseIndex
                && left.ActionPhaseStartedAtTick == right.ActionPhaseStartedAtTick
                && left.ActionPhaseEndsAtTick == right.ActionPhaseEndsAtTick
                && left.ActionStartedAtTick == right.ActionStartedAtTick
                && left.ActionInstanceId == right.ActionInstanceId
                && left.ComboIndex == right.ComboIndex
                && left.LockedYaw == right.LockedYaw
                && left.ActionClaimedTick == right.ActionClaimedTick
                && left.ActionRequestId == right.ActionRequestId
                && left.ActionTargetNetworkId == right.ActionTargetNetworkId
                && left.BufferedInputUntilTick == right.BufferedInputUntilTick
                && left.BufferedButtons == right.BufferedButtons
                && left.BufferedActionYaw == right.BufferedActionYaw
                && left.Stamina == right.Stamina
                && left.StaminaRegenBlockedUntilTick == right.StaminaRegenBlockedUntilTick
                && left.DodgeIFramesUntilTick == right.DodgeIFramesUntilTick
                && left.HealthCurrent == right.HealthCurrent
                && left.HealthMax == right.HealthMax
                && left.LastDamagedTick == right.LastDamagedTick
                && left.DeathTick == right.DeathTick
                && left.RespawnAtTick == right.RespawnAtTick
                && left.SpawnProtectionUntilTick == right.SpawnProtectionUntilTick
                && left.IsDead == right.IsDead
                && left.AbilityOneCharges == right.AbilityOneCharges
                && left.AbilityTwoCharges == right.AbilityTwoCharges
                && left.AbilityThreeCharges == right.AbilityThreeCharges
                && left.AbilityOneReadyAtTick == right.AbilityOneReadyAtTick
                && left.AbilityTwoReadyAtTick == right.AbilityTwoReadyAtTick
                && left.AbilityThreeReadyAtTick == right.AbilityThreeReadyAtTick
                && left.PredictedStatusCount == right.PredictedStatusCount
                && left.MoveSpeed == right.MoveSpeed
                && left.PendingImpulse.x == right.PendingImpulse.x
                && left.PendingImpulse.y == right.PendingImpulse.y
                && left.PendingImpulse.z == right.PendingImpulse.z;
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
            writer.WriteSingle(value.Yaw);
            writer.WriteUInt32(value.CombatModeUntilTick);
            writer.WriteUInt16(value.EquippedWeaponId);
            writer.WriteUInt16(value.ActionId);
            writer.WriteUInt8Unpacked(value.ActionPhaseIndex);
            writer.WriteUInt32(value.ActionPhaseStartedAtTick);
            writer.WriteUInt32(value.ActionPhaseEndsAtTick);
            writer.WriteUInt32(value.ActionStartedAtTick);
            writer.WriteUInt32(value.ActionInstanceId);
            writer.WriteUInt8Unpacked(value.ComboIndex);
            writer.WriteSingle(value.LockedYaw);
            writer.WriteUInt32(value.ActionClaimedTick);
            writer.WriteUInt16(value.ActionRequestId);
            writer.WriteUInt32(value.ActionTargetNetworkId);
            writer.WriteUInt32(value.BufferedInputUntilTick);
            writer.WriteUInt8Unpacked((byte)value.BufferedButtons);
            writer.WriteSingle(value.BufferedActionYaw);
            writer.WriteSingle(value.Stamina);
            writer.WriteUInt32(value.StaminaRegenBlockedUntilTick);
            writer.WriteUInt32(value.DodgeIFramesUntilTick);
            writer.WriteSingle(value.HealthCurrent);
            writer.WriteSingle(value.HealthMax);
            writer.WriteUInt32(value.LastDamagedTick);
            writer.WriteUInt32(value.DeathTick);
            writer.WriteUInt32(value.RespawnAtTick);
            writer.WriteUInt32(value.SpawnProtectionUntilTick);
            writer.WriteBoolean(value.IsDead);
            writer.WriteUInt8Unpacked(value.AbilityOneCharges);
            writer.WriteUInt8Unpacked(value.AbilityTwoCharges);
            writer.WriteUInt8Unpacked(value.AbilityThreeCharges);
            writer.WriteUInt32(value.AbilityOneReadyAtTick);
            writer.WriteUInt32(value.AbilityTwoReadyAtTick);
            writer.WriteUInt32(value.AbilityThreeReadyAtTick);
            writer.WriteUInt8Unpacked(value.PredictedStatusCount);
            writer.WriteSingle(value.MoveSpeed);
            writer.WriteSingle(value.PendingImpulse.x);
            writer.WriteSingle(value.PendingImpulse.y);
            writer.WriteSingle(value.PendingImpulse.z);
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
                Yaw = reader.ReadSingle(),
                CombatModeUntilTick = reader.ReadUInt32(),
                EquippedWeaponId = reader.ReadUInt16(),
                ActionId = reader.ReadUInt16(),
                ActionPhaseIndex = reader.ReadUInt8Unpacked(),
                ActionPhaseStartedAtTick = reader.ReadUInt32(),
                ActionPhaseEndsAtTick = reader.ReadUInt32(),
                ActionStartedAtTick = reader.ReadUInt32(),
                ActionInstanceId = reader.ReadUInt32(),
                ComboIndex = reader.ReadUInt8Unpacked(),
                LockedYaw = reader.ReadSingle(),
                ActionClaimedTick = reader.ReadUInt32(),
                ActionRequestId = reader.ReadUInt16(),
                ActionTargetNetworkId = reader.ReadUInt32(),
                BufferedInputUntilTick = reader.ReadUInt32(),
                BufferedButtons = (PlayerInputButtons)reader.ReadUInt8Unpacked(),
                BufferedActionYaw = reader.ReadSingle(),
                Stamina = reader.ReadSingle(),
                StaminaRegenBlockedUntilTick = reader.ReadUInt32(),
                DodgeIFramesUntilTick = reader.ReadUInt32(),
                HealthCurrent = reader.ReadSingle(),
                HealthMax = reader.ReadSingle(),
                LastDamagedTick = reader.ReadUInt32(),
                DeathTick = reader.ReadUInt32(),
                RespawnAtTick = reader.ReadUInt32(),
                SpawnProtectionUntilTick = reader.ReadUInt32(),
                IsDead = reader.ReadBoolean(),
                AbilityOneCharges = reader.ReadUInt8Unpacked(),
                AbilityTwoCharges = reader.ReadUInt8Unpacked(),
                AbilityThreeCharges = reader.ReadUInt8Unpacked(),
                AbilityOneReadyAtTick = reader.ReadUInt32(),
                AbilityTwoReadyAtTick = reader.ReadUInt32(),
                AbilityThreeReadyAtTick = reader.ReadUInt32(),
                PredictedStatusCount = reader.ReadUInt8Unpacked(),
                MoveSpeed = reader.ReadSingle(),
                PendingImpulse = new float3(
                    reader.ReadSingle(),
                    reader.ReadSingle(),
                    reader.ReadSingle()
                )
            };
        }
    }
}
