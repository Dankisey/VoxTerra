using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class LastKnownInputTests
    {
        private const uint LOCAL_TICK = 12u;
        private const uint NETWORK_TICK = 4012u;
        private const ushort REQUEST_ID = 7;
        private const float LOOK_YAW = 1.3f;
        private const float LOOK_PITCH = -0.4f;
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;

        private MovementTestWorld _world;
        private readonly CombatModeRules _combatModeRules;
        private readonly PlayerSimulationStep _playerSimulationStep;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public LastKnownInputTests()
        {
            _combatModeRules = _testComposition.Get<CombatModeRules>();
            _playerSimulationStep = _testComposition.Get<PlayerSimulationStep>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void Filled_KeepsTheLookOfTheLastRealCommand()
        {
            LastKnownInput known = new LastKnownInput();
            known.Remember(RealCommand());

            InputCommand filled = known.Filled(MissingCommand(LOCAL_TICK + 1u));

            Assert.That(filled.Yaw, Is.EqualTo(LOOK_YAW));
            Assert.That(filled.Pitch, Is.EqualTo(LOOK_PITCH));
        }

        [Test]
        public void Filled_KeepsMovementAndHeldButtons_ButRepeatsNoPress()
        {
            LastKnownInput known = new LastKnownInput();
            known.Remember(RealCommand());

            InputCommand filled = known.Filled(MissingCommand(LOCAL_TICK + 1u));

            Assert.That(filled.MoveAxis, Is.EqualTo(RealCommand().MoveAxis));
            Assert.That(filled.HeldButtons, Is.EqualTo(PlayerInputButtons.Run));
            Assert.That(filled.IsJumpHeld, Is.True);
            Assert.That(filled.RequestId, Is.EqualTo(REQUEST_ID));
            Assert.That(filled.PressedButtons, Is.EqualTo(PlayerInputButtons.None));
        }

        [Test]
        public void Step_OnAMissingTickOutsideCombatMode_KeepsTheBodyYaw()
        {
            LastKnownInput known = new LastKnownInput();
            known.Remember(StandingCommand());
            PlayerSimulationState state = StandingStateLongAfterCombat();
            float bodyYawBefore = state.Movement.Yaw;

            PlayerSimulationState result = _playerSimulationStep.Execute(
                state,
                known.Filled(MissingCommand(LOCAL_TICK + 1u)),
                Body(),
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );

            Assert.That(_combatModeRules.IsActive(state.CombatModeUntilTick, NETWORK_TICK + 1u), Is.False);
            Assert.That(result.Movement.Yaw, Is.EqualTo(bodyYawBefore));
        }

        [Test]
        public void Step_OnAMissingTickInsideCombatMode_KeepsFollowingTheLook()
        {
            LastKnownInput known = new LastKnownInput();
            known.Remember(StandingCommand());
            PlayerSimulationState state = StandingStateLongAfterCombat();
            state.CombatModeUntilTick = NETWORK_TICK + CombatModeRules.ACTION_DURATION_TICKS;

            PlayerSimulationState result = _playerSimulationStep.Execute(
                state,
                known.Filled(MissingCommand(LOCAL_TICK + 1u)),
                Body(),
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );

            Assert.That(result.Movement.Yaw, Is.EqualTo(LOOK_YAW).Within(1e-5f));
        }

        private InputCommand RealCommand()
        {
            return new InputCommand(
                LOCAL_TICK,
                new float2(0f, 1f),
                LOOK_YAW,
                LOOK_PITCH,
                true,
                PlayerInputButtons.Run,
                PlayerInputButtons.Dodge,
                byte.MinValue,
                REQUEST_ID,
                NETWORK_TICK
            );
        }

        private InputCommand StandingCommand()
        {
            return new InputCommand(LOCAL_TICK, float2.zero, LOOK_YAW, LOOK_PITCH, false)
            {
                ClaimedTick = NETWORK_TICK
            };
        }

        private InputCommand MissingCommand(uint tick)
        {
            InputCommand missing = default(InputCommand);
            missing.SetTick(tick);
            missing.ClaimedTick = NETWORK_TICK + (tick - LOCAL_TICK);

            return missing;
        }

        private PlayerSimulationState StandingStateLongAfterCombat()
        {
            const float BODY_YAW = -0.7f;

            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new GroundPositionFinder().At(0.5f, 0.5f),
                    Rotation = quaternion.RotateY(BODY_YAW),
                    Yaw = BODY_YAW,
                    IsGrounded = true
                },
                CombatModeUntilTick = NETWORK_TICK - CombatModeRules.ACTION_DURATION_TICKS
            };
        }

        private MovementBody Body()
        {
            return new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
        }
    }
}
