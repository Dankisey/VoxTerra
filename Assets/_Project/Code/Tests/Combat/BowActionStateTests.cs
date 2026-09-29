using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Натяжение лука — часть предсказываемого действия игрока, а не презентации.</summary>
    [TestFixture]
    public sealed class BowActionStateTests
    {
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;

        private MovementTestWorld _world;
        private MeleeWeaponDefinition _katana;
        private BowWeaponDefinition _bowWeapon;
        private BowWeaponDefinition _bow;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            CombatCatalogData catalog = CombatCatalogDefaults.CreateM5Baseline();
            _katana = catalog.MeleeWeaponById((ushort)CombatActionId.Katana);
            _bowWeapon = catalog.BowWeaponById((ushort)CombatActionId.Bow);
            _bow = _bowWeapon;
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void ReleaseBeforeMinimumDraw_CancelsTheAction()
        {
            PlayerSimulationState state = BowState();

            state = Execute(state, Command(0u, true, PlayerInputButtons.PrimaryAttack));
            state = Execute(state, Command((uint)_bow.MinDrawTicks - 1u, false));

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(state.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Neutral));
        }

        [Test]
        public void ReleaseAfterMinimumDraw_StartsReleaseAndLimitsMovementWhileDrawing()
        {
            PlayerSimulationState state = BowState();

            state = Execute(state, Command(0u, true, PlayerInputButtons.PrimaryAttack, new float2(0f, 1f)));

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Bow));
            Assert.That(state.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Draw));
            Assert.That(state.Movement.Velocity.z, Is.EqualTo(SPEED * _bow.MovementMultiplier).Within(0.0001f));

            state = Execute(state, Command((uint)_bow.MinDrawTicks, false));

            Assert.That(state.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Release));
            Assert.That(state.Action.PhaseStartedAtTick, Is.EqualTo((uint)_bow.MinDrawTicks));
        }

        [Test]
        public void Charge_ClampsAtTheConfiguredMaximum()
        {
            float atMinimum = BowDraw.Charge01(_bow, 10u, 10u + (uint)_bow.MinDrawTicks);
            float atMaximum = BowDraw.Charge01(_bow, 10u, 10u + (uint)_bow.MaxDrawTicks);
            float afterMaximum = BowDraw.Charge01(_bow, 10u, 10u + (uint)_bow.MaxDrawTicks + 100u);

            Assert.That(atMinimum, Is.EqualTo(0f));
            Assert.That(atMaximum, Is.EqualTo(1f));
            Assert.That(afterMaximum, Is.EqualTo(1f));
            Assert.That(BowDraw.Speed(_bow, 10u, 10u + (uint)_bow.MaxDrawTicks), Is.EqualTo(_bow.MaxSpeed));
            Assert.That(BowDraw.DamageMultiplier(_bow, 10u, 10u + (uint)_bow.MaxDrawTicks), Is.EqualTo(_bow.MaxDamageMultiplier));
        }

        [Test]
        public void DrawingBow_ExtendsCombatModePastTheInitialAttackDuration()
        {
            PlayerSimulationState state = BowState();

            for (uint tick = 0u; tick <= CombatModeRules.ACTION_DURATION_TICKS; tick++)
            {
                PlayerInputButtons pressed = tick == 0u ? PlayerInputButtons.PrimaryAttack : PlayerInputButtons.None;
                state = Execute(state, Command(tick, true, pressed));
            }

            Assert.That(CombatModeRules.IsActive(state.CombatModeUntilTick, CombatModeRules.ACTION_DURATION_TICKS), Is.True);
            Assert.That(
                state.CombatModeUntilTick,
                Is.EqualTo(CombatModeRules.ACTION_DURATION_TICKS * 2u)
            );
        }

        private PlayerSimulationState Execute(PlayerSimulationState state, InputCommand input)
        {
            return PlayerSimulationStep.Execute(
                state,
                input,
                new MovementBody
                {
                    Radius = MovementTestWorld.CHARACTER_RADIUS,
                    Height = MovementTestWorld.CHARACTER_HEIGHT,
                    Speed = SPEED,
                    JumpSpeed = JUMP_SPEED
                },
                _world,
                _world.MovementSettings,
                DodgeDefinition.Default,
                _katana,
                _bowWeapon
            );
        }

        private static InputCommand Command(uint tick, bool isHeld, PlayerInputButtons pressed = PlayerInputButtons.None, float2 moveAxis = default)
        {
            return new InputCommand(
                tick,
                moveAxis,
                0f,
                0f,
                false,
                isHeld ? PlayerInputButtons.PrimaryAttack : PlayerInputButtons.None,
                pressed,
                byte.MinValue,
                1
            );
        }

        private static PlayerSimulationState BowState()
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = MovementTestWorld.GroundPosition(0.5f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                EquippedWeaponId = (ushort)CombatActionId.Bow,
                Stamina = DodgeDefinition.Default.StaminaMax
            };
        }
    }
}
