using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class BowActionStateTests
    {
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;

        private MovementTestWorld _world;
        private MeleeWeaponDefinition _katana;
        private BowWeaponDefinition _bowWeapon;
        private ChargeHoldRuleData _draw;
        private ChargedShotCombatEffectData _arrowShot;
        private readonly ActionCharge _actionCharge;
        private readonly ActionInputRules _actionInputRules;
        private readonly ChargedShots _chargedShots;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly CombatModeRules _combatModeRules;
        private readonly PlayerSimulationStep _playerSimulationStep;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public BowActionStateTests()
        {
            _actionCharge = _testComposition.Get<ActionCharge>();
            _actionInputRules = _testComposition.Get<ActionInputRules>();
            _chargedShots = _testComposition.Get<ChargedShots>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _combatModeRules = _testComposition.Get<CombatModeRules>();
            _playerSimulationStep = _testComposition.Get<PlayerSimulationStep>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            CombatCatalogData catalog = _combatCatalogDefaults.CreateBaseline();
            _katana = catalog.MeleeWeaponById((ushort)CombatActionId.Katana);
            _bowWeapon = catalog.BowWeaponById((ushort)CombatActionId.Bow);
            _draw = _actionInputRules.ChargeOf(_bowWeapon.Shot);
            _arrowShot = ArrowShotOf(_bowWeapon.Shot);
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
            state = Execute(state, Command((uint)_draw.MinChargeTicks - 1u, false));

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(state.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Neutral));
        }

        [Test]
        public void ReleaseAfterMinimumDraw_StartsReleaseAndLimitsMovementWhileDrawing()
        {
            PlayerSimulationState state = BowState();

            state = Execute(state, Command(0u, true, PlayerInputButtons.PrimaryAttack, new float2(0f, 1f)));

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Bow));
            Assert.That(state.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Draw));
            Assert.That(state.Movement.Velocity.z, Is.EqualTo(SPEED * _draw.MovementMultiplier).Within(0.0001f));

            state = Execute(state, Command((uint)_draw.MinChargeTicks, false));

            Assert.That(state.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Release));
            Assert.That(state.Combat.Action.PhaseStartedAtTick, Is.EqualTo((uint)_draw.MinChargeTicks));
        }

        [Test]
        public void Charge_ClampsAtTheConfiguredMaximum()
        {
            float atMinimum = ChargeFractionAt(10u, 10u + (uint)_draw.MinChargeTicks);
            float atMaximum = ChargeFractionAt(10u, 10u + (uint)_draw.MaxChargeTicks);
            float afterMaximum = ChargeFractionAt(10u, 10u + (uint)_draw.MaxChargeTicks + 100u);

            Assert.That(atMinimum, Is.EqualTo(0f));
            Assert.That(atMaximum, Is.EqualTo(1f));
            Assert.That(afterMaximum, Is.EqualTo(1f));
            Assert.That(_chargedShots.SpeedOf(_arrowShot, atMaximum), Is.EqualTo(_arrowShot.MaxSpeed));
            Assert.That(_chargedShots.DamageMultiplierOf(_arrowShot, atMaximum), Is.EqualTo(_arrowShot.MaxDamageMultiplier));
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

            Assert.That(_combatModeRules.IsActive(state.CombatModeUntilTick, CombatModeRules.ACTION_DURATION_TICKS), Is.True);
            Assert.That(
                state.CombatModeUntilTick,
                Is.EqualTo(CombatModeRules.ACTION_DURATION_TICKS * 2u)
            );
        }

        private float ChargeFractionAt(uint startedAtTick, uint tick)
        {
            uint chargeTicks = _actionCharge.TicksAt(_draw, startedAtTick, tick);

            return _actionCharge.Fraction(_draw, chargeTicks);
        }

        private ChargedShotCombatEffectData ArrowShotOf(CombatActionDefinition shot)
        {
            foreach (ActionInstructionData instruction in shot.Instructions)
            {
                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is ChargedShotCombatEffectData arrowShot)
                        return arrowShot;
                }
            }

            return null;
        }

        private PlayerSimulationState Execute(PlayerSimulationState state, InputCommand input)
        {
            return _playerSimulationStep.Execute(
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
                new PlayerCombatContent(new DodgeDefinition())
                    .WithKatana(_katana)
                    .WithBow(_bowWeapon)
            );
        }

        private InputCommand Command(uint tick, bool isHeld, PlayerInputButtons pressed = PlayerInputButtons.None, float2 moveAxis = default)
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

        private PlayerSimulationState BowState()
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new GroundPositionFinder().At(0.5f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                Combat = { EquippedWeaponId = (ushort)CombatActionId.Bow },
                Stamina = { Current = new DodgeDefinition().StaminaMax },
            };
        }
    }
}
