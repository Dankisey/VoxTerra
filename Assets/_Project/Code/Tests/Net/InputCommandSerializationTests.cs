using System;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using FishNet.Serializing;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Net
{
    /// <summary>Частый сетевой контракт ввода не должен молча терять боевые поля.</summary>
    [TestFixture]
    public sealed class InputCommandSerializationTests
    {
        // FishNet packs UInt16/UInt32 values. These are the on-wire payload sizes for the
        // fixed representative inputs below, not a sum of the unmanaged field sizes.
        // Двенадцать байт из них — положение камеры: прицел выходит из неё, и считать его
        // по формуле нельзя, пока камера едет к плечу. Ещё двенадцать — точка под перекрестием
        // и упакованный номер цели под ним.
        private const int INPUT_COMMAND_BYTES = 49;
        // Упакованный номер цели таргетной способности на этих данных — ноль и один байт.
        // Кадры рывка и защита появления ушли в статусы и из снимка — минус их упакованные 1 и 2 байта.
        // Номер боевого действия в состоянии — плюс два неупакованных байта.
        // Тик отпускания заряжаемого действия — плюс упакованный байт на этих данных.
        // Лазание: режим, сторона, отпускание пробела, два упакованных тика и две точки подтягивания — плюс 29 байт; сторона начала перехода — ещё байт; точка излома пути — ещё 12.
        // Планер: четыре признака, четыре числа и тики удержания пробела — плюс 21 байт.
        private const int PLAYER_RECONCILE_SNAPSHOT_BYTES = 184;

        [Test]
        public void InputCommand_SurvivesSerialization()
        {
            InputCommand source = new InputCommand(
                123u,
                new float2(-0.25f, 0.75f),
                1.2f,
                -0.4f,
                true,
                PlayerInputButtons.PrimaryAttack | PlayerInputButtons.AbilityOne,
                PlayerInputButtons.Dodge | PlayerInputButtons.AbilityOne,
                180,
                42,
                121u,
                new float3(2.5f, 1.75f, -3.25f),
                new float3(4f, 1.5f, 12.25f),
                7u
            );

            Writer writer = new Writer();
            writer.WriteInputCommand(source);

            ArraySegment<byte> bytes = writer.GetArraySegment();
            Reader reader = new Reader(bytes, null);
            InputCommand received = reader.ReadInputCommand();

            Assert.That(InputCommandSerializer.CompareInputCommand(source, received), Is.True);
            Assert.That(received.CameraPosition, Is.EqualTo(source.CameraPosition));
            Assert.That(received.AimPoint, Is.EqualTo(source.AimPoint));
            Assert.That(received.AimTargetNetworkId, Is.EqualTo(source.AimTargetNetworkId));
            Assert.That(bytes.Count, Is.EqualTo(INPUT_COMMAND_BYTES));
        }

        [Test]
        public void PlayerReconcileSnapshot_SurvivesSerialization()
        {
            PlayerSimulationState state = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new float3(1.5f, 2.5f, 3.5f),
                    Velocity = new float3(-1f, 0.25f, 4f),
                    Yaw = 1.25f,
                    IsGrounded = true,
                    IsSwimming = true,
                    StepUpDirection = new float3(0f, 0f, 1f)
                },
                CombatModeUntilTick = 101u,
                EquippedWeaponId = (ushort)CombatActionId.Bow,
                Action = new CombatActionState
                {
                    ActionId = 7,
                    DefinitionId = 101,
                    PhaseIndex = 2,
                    PhaseStartedAtTick = 98u,
                    PhaseEndsAtTick = 105u,
                    ActionStartedAtTick = 94u,
                    ReleasedAtTick = 99u,
                    ActionInstanceId = 17u,
                    ComboIndex = 3,
                    LockedYaw = -0.75f,
                    ClaimedTick = 94u,
                    RequestId = 42
                },
                BufferedInputUntilTick = 112u,
                BufferedButtons = PlayerInputButtons.AbilityThree,
                BufferedActionYaw = 0.75f,
                Stamina = 65f,
                StaminaRegenBlockedUntilTick = 125u,
                HealthCurrent = 75f,
                HealthMax = 100f,
                LastDamagedTick = 101u,
                DeathTick = 0u,
                RespawnAtTick = 190u,
                IsDead = true,
                AbilityOneCharges = 2,
                AbilityTwoCharges = 1,
                AbilityThreeCharges = 0,
                AbilityOneReadyAtTick = 120u,
                AbilityTwoReadyAtTick = 130u,
                AbilityThreeReadyAtTick = 140u,
                PredictedStatusCount = 2,
                MoveSpeed = 6.5f,
                SwimSpeedShare = 0.8f,
                PendingImpulse = new float3(2f, 0f, -3f),
                Climb = new ClimbState
                {
                    Mode = ClimbMode.Mantling,
                    Wall = ClimbWallSide.NegativeZ,
                    FromWall = ClimbWallSide.PositiveX,
                    HasReleasedJump = true,
                    GrabBlockedUntilTick = 103u,
                    TransitionProgress = 0.375f,
                    TransitionFrom = new float3(0.5f, 11.5f, 1.6f),
                    TransitionVia = new float3(2.41f, 11.5f, 1.6f),
                    TransitionTo = new float3(0.5f, 13f, 2.45f)
                },
                Glide = new GlideState
                {
                    IsOpen = true,
                    HasReleasedJump = true,
                    JumpHeldTicks = 5,
                    IsJumpLocked = true,
                    IsStalled = true,
                    Pitch = -0.4f,
                    Bank = 0.25f,
                    Speed = 12.5f,
                    Lift = 3.25f
                }
            };
            PlayerReconcileSnapshot source = new PlayerReconcileSnapshot(99u, state);

            Writer writer = new Writer();
            writer.WritePlayerReconcileSnapshot(source);

            ArraySegment<byte> bytes = writer.GetArraySegment();
            Reader reader = new Reader(bytes, null);
            PlayerReconcileSnapshot received = reader.ReadPlayerReconcileSnapshot();

            Assert.That(PlayerReconcileSnapshotSerializer.ComparePlayerReconcileSnapshot(source, received), Is.True);
            Assert.That(received.ToState().Movement.Rotation, Is.EqualTo(quaternion.RotateY(state.Movement.Yaw)));
            Assert.That(received.ToState().Climb.TransitionTo, Is.EqualTo(state.Climb.TransitionTo));
            Assert.That(received.ToState().Climb.FromWall, Is.EqualTo(state.Climb.FromWall));
            Assert.That(received.ToState().Climb.Wall, Is.EqualTo(state.Climb.Wall));
            Assert.That(received.ToState().Movement.StepUpDirection, Is.EqualTo(state.Movement.StepUpDirection));
            Assert.That(received.ToState().Movement.IsSwimming, Is.True);
            Assert.That(received.ToState().SwimSpeedShare, Is.EqualTo(state.SwimSpeedShare));
            Assert.That(received.ToState().Glide.IsOpen, Is.True);
            Assert.That(received.ToState().Glide.Speed, Is.EqualTo(state.Glide.Speed));
            Assert.That(bytes.Count, Is.EqualTo(PLAYER_RECONCILE_SNAPSHOT_BYTES));
        }
    }
}
