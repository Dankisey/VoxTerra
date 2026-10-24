using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class PlayerSimulationStepTests
    {
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;
        private const uint INPUT_TICK = 10u;
        private const uint STAGGER_END_TICK = 20u;
        private const float TOLERANCE = 0.0001f;

        private MovementTestWorld _world;
        private readonly AbilityDefinition.AbilityDefinitionCreator _abilityDefinitionCreator;
        private readonly ActionInputRules _actionInputRules;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly MovementStep _movementStep;
        private readonly PlayerSimulationStep _playerSimulationStep;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PlayerSimulationStepTests()
        {
            _abilityDefinitionCreator = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>();
            _actionInputRules = _testComposition.Get<ActionInputRules>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _movementStep = _testComposition.Get<MovementStep>();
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
        public void Execute_ReplayOfTheSameStateAndInputIsIdentical()
        {
            float3 position = new GroundPositionFinder().At(0.5f, 0.5f);
            PlayerSimulationState source = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = position,
                    Velocity = float3.zero,
                    Direction = float3.zero,
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                CombatModeUntilTick = 90u,
                Stamina = { Current = 70f },
                Abilities = { SlotOneCharges = 2 },
            };
            MovementBody body = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
            InputCommand input = new InputCommand(1u, new float2(1f, 0f), 0.2f, 0f, false);

            PlayerSimulationState first = _playerSimulationStep.Execute(
                source,
                input,
                body,
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );
            PlayerSimulationState replay = _playerSimulationStep.Execute(
                source,
                input,
                body,
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );

            Assert.That(first.Movement.Position, Is.EqualTo(replay.Movement.Position));
            Assert.That(first.Movement.Velocity, Is.EqualTo(replay.Movement.Velocity));
            Assert.That(first.Movement.Yaw, Is.EqualTo(replay.Movement.Yaw));
            Assert.That(first.CombatModeUntilTick, Is.EqualTo(source.CombatModeUntilTick));
            Assert.That(first.Stamina.Current, Is.EqualTo(source.Stamina.Current + new DodgeDefinition().StaminaRegenPerTick));
            Assert.That(first.Abilities.SlotOneCharges, Is.EqualTo(source.Abilities.SlotOneCharges));
        }

        [Test]
        public void Execute_CustomInputBufferExpiresOnTheClaimedTickBoundary()
        {
            const uint BUFFER_TICKS = 7u;
            const uint LOCAL_TICK = 12u;
            const uint CLAIMED_TICK = 1000u;
            const ushort REQUEST_ID = 1;
            const uint STAGGER_EXTRA_TICKS = 2u;

            PlayerCombatContent combatContent = new PlayerCombatContent(new DodgeDefinition())
                .WithInputBufferTicks(BUFFER_TICKS);
            PlayerSimulationState source = StaggeredState();
            source.Combat.Action.PhaseEndsAtTick = CLAIMED_TICK + BUFFER_TICKS + STAGGER_EXTRA_TICKS;
            source.Stamina.Current = new DodgeDefinition().StaminaMax;
            InputCommand press = new InputCommand(
                LOCAL_TICK,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.Dodge,
                byte.MinValue,
                REQUEST_ID,
                CLAIMED_TICK
            );

            PlayerSimulationState buffered = Execute(source, press, combatContent);

            Assert.That(buffered.Combat.BufferedButtons, Is.EqualTo(PlayerInputButtons.Dodge));
            Assert.That(buffered.Combat.BufferedInputUntilTick, Is.EqualTo(CLAIMED_TICK + BUFFER_TICKS));

            InputCommand beforeExpiry = new InputCommand(LOCAL_TICK + BUFFER_TICKS - 1u, float2.zero, 0f, 0f, false)
            {
                ClaimedTick = CLAIMED_TICK + BUFFER_TICKS - 1u
            };
            PlayerSimulationState stillBuffered = Execute(buffered, beforeExpiry, combatContent);

            Assert.That(stillBuffered.Combat.BufferedButtons, Is.EqualTo(PlayerInputButtons.Dodge));
            Assert.That(stillBuffered.Combat.BufferedInputUntilTick, Is.EqualTo(CLAIMED_TICK + BUFFER_TICKS));

            InputCommand atExpiry = new InputCommand(LOCAL_TICK + BUFFER_TICKS, float2.zero, 0f, 0f, false)
            {
                ClaimedTick = CLAIMED_TICK + BUFFER_TICKS
            };
            PlayerSimulationState expired = Execute(stillBuffered, atExpiry, combatContent);

            Assert.That(expired.Combat.BufferedButtons, Is.EqualTo(PlayerInputButtons.None));
            Assert.That(expired.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Stagger));
        }

        [Test]
        public void Execute_BowReplayPreservesChargeReleaseAndAbilityRecharge()
        {
            const uint LOCAL_TICK = 12u;
            const uint CLAIMED_TICK = 1000u;
            const ushort REQUEST_ID = 9;
            const ushort ABILITY_ID = 1;
            const int COOLDOWN_TICKS = 30;
            const int MAX_CHARGES = 2;
            const float STAMINA = 60f;

            CombatCatalogData catalog = _combatCatalogDefaults.CreateBaseline();
            AbilityDefinition ability = null;

            try
            {
                BowWeaponDefinition bow = catalog.BowWeaponById((ushort)CombatActionId.Bow);
                ChargeHoldRuleData draw = _actionInputRules.ChargeOf(bow.Shot);
                ability = _abilityDefinitionCreator.Create(
                    ABILITY_ID,
                    new SelfCombatTargetingData(),
                    new HealCombatEffectData(1f)
                )
                    .WithCooldownTicks(COOLDOWN_TICKS)
                    .WithMaxCharges(MAX_CHARGES);
                PlayerCombatContent combatContent = new PlayerCombatContent(new DodgeDefinition())
                    .WithBow(bow)
                    .WithAbilities(new AbilitySlots(ability, null, null));
                PlayerSimulationState source = new PlayerSimulationState
                {
                    Movement = new MovementState
                    {
                        Position = new GroundPositionFinder().At(0.5f, 0.5f),
                        Rotation = quaternion.identity,
                        IsGrounded = true
                    },
                    Combat = { EquippedWeaponId = (ushort)CombatActionId.Bow },
                    Stamina = { Current = STAMINA, RegenBlockedUntilTick = CLAIMED_TICK + COOLDOWN_TICKS },
                    Abilities = { SlotOneReadyAtTick = CLAIMED_TICK + 1u },
                };
                InputCommand start = new InputCommand(
                    LOCAL_TICK,
                    new float2(0f, 1f),
                    0f,
                    0f,
                    false,
                    PlayerInputButtons.PrimaryAttack,
                    PlayerInputButtons.PrimaryAttack,
                    byte.MinValue,
                    REQUEST_ID,
                    CLAIMED_TICK
                );
                PlayerSimulationState snapshot = Execute(source, start, combatContent);

                Assert.That(snapshot.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Bow));
                Assert.That(snapshot.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Draw));
                Assert.That(snapshot.Combat.Action.ActionStartedAtTick, Is.EqualTo(CLAIMED_TICK));
                Assert.That(snapshot.Combat.Action.RequestId, Is.EqualTo(REQUEST_ID));
                Assert.That(snapshot.Movement.Velocity.z, Is.EqualTo(SPEED * draw.MovementMultiplier).Within(TOLERANCE));
                Assert.That(snapshot.Stamina.Current, Is.EqualTo(STAMINA));
                Assert.That(snapshot.Abilities.SlotOneCharges, Is.EqualTo(0));

                uint releasedAtTick = CLAIMED_TICK + (uint)draw.MinChargeTicks;
                InputCommand[] commands = new InputCommand[draw.MinChargeTicks];

                for (int index = 0; index < commands.Length; index++)
                {
                    uint offset = (uint)(index + 1);
                    bool isHeld = index < commands.Length - 1;
                    commands[index] = new InputCommand(
                        LOCAL_TICK + offset,
                        float2.zero,
                        0f,
                        0f,
                        false,
                        isHeld ? PlayerInputButtons.PrimaryAttack : PlayerInputButtons.None,
                        PlayerInputButtons.None,
                        byte.MinValue,
                        REQUEST_ID,
                        CLAIMED_TICK + offset
                    );
                }

                PlayerSimulationState[] expected = new PlayerSimulationState[commands.Length];
                PlayerSimulationState first = snapshot;

                for (int index = 0; index < commands.Length; index++)
                {
                    first = Execute(first, commands[index], combatContent);
                    expected[index] = first;

                    if (index < commands.Length - 1)
                        Assert.That(first.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Draw));
                }

                Assert.That(expected[0].Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Draw));
                Assert.That(expected[0].Abilities.SlotOneCharges, Is.EqualTo(1));
                Assert.That(first.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Release));
                Assert.That(first.Combat.Action.PhaseStartedAtTick, Is.EqualTo(releasedAtTick));
                Assert.That(first.Combat.Action.ReleasedAtTick, Is.EqualTo(releasedAtTick));
                Assert.That(first.Combat.Action.ActionStartedAtTick, Is.EqualTo(CLAIMED_TICK));
                Assert.That(first.Combat.Action.RequestId, Is.EqualTo(REQUEST_ID));
                Assert.That(first.Stamina.Current, Is.EqualTo(STAMINA));
                Assert.That(first.Abilities.SlotOneCharges, Is.EqualTo(1));
                Assert.That(first.Abilities.SlotOneReadyAtTick, Is.EqualTo(CLAIMED_TICK + 1u + COOLDOWN_TICKS));

                PlayerSimulationState replay = snapshot;

                for (int index = 0; index < commands.Length; index++)
                {
                    replay = Execute(replay, commands[index], combatContent);

                    Assert.That(replay, Is.EqualTo(expected[index]));
                }
            }
            finally
            {
                Object.DestroyImmediate(ability);
                IEnumerable<ScriptableObject>[] definitions =
                {
                    catalog.Abilities,
                    catalog.Actions,
                    catalog.Statuses,
                    catalog.Stats,
                    catalog.DamageTypes,
                    catalog.Weapons,
                    catalog.Projectiles,
                    catalog.Zones,
                    catalog.EffectSets
                };
                HashSet<ScriptableObject> created = new HashSet<ScriptableObject>();

                foreach (IEnumerable<ScriptableObject> group in definitions)
                {
                    foreach (ScriptableObject definition in group)
                    {
                        if (created.Add(definition))
                            Object.DestroyImmediate(definition);
                    }
                }
            }
        }

        [Test]
        public void Execute_FreeModeTurnsTheBodyTowardMovementDirection()
        {
            float3 position = new GroundPositionFinder().At(0.5f, 0.5f);
            PlayerSimulationState source = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = position,
                    Rotation = quaternion.identity,
                    IsGrounded = true
                }
            };
            MovementBody body = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
            InputCommand input = new InputCommand(10u, new float2(0f, 1f), math.radians(90f), 0f, false);
            float3 direction = _movementStep.WorldDirectionOf(input.MoveAxis, input.Yaw);
            float expectedYaw = _movementStep.YawOf(_movementStep.TurnedTowards(quaternion.identity, direction, _world.MovementSettings)
            );

            PlayerSimulationState result = _playerSimulationStep.Execute(
                source,
                input,
                body,
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );

            Assert.AreEqual(expectedYaw, result.Movement.Yaw, 0.0001f);
        }

        [Test]
        public void Execute_CombatModeTurnsTheBodyToLookWithinTheSameTick()
        {
            float3 position = new GroundPositionFinder().At(0.5f, 0.5f);
            PlayerSimulationState source = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = position,
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                CombatModeUntilTick = 20u
            };
            MovementBody body = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
            InputCommand input = new InputCommand(10u, float2.zero, math.radians(-120f), 0f, false);

            PlayerSimulationState result = _playerSimulationStep.Execute(
                source,
                input,
                body,
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );

            Assert.AreEqual(input.Yaw, result.Movement.Yaw, 0.0001f);
        }

        [Test]
        public void Execute_StartedAbilityStartsCombatModeAndUsesLookYawInTheSameTick()
        {
            float3 position = new GroundPositionFinder().At(0.5f, 0.5f);
            PlayerSimulationState source = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = position,
                    Rotation = quaternion.identity,
                    IsGrounded = true
                }
            };
            MovementBody body = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
            InputCommand input = new InputCommand(
                10u,
                float2.zero,
                math.radians(75f),
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.PrimaryAttack,
                byte.MinValue,
                1
            );

            AbilityDefinition ability = _abilityDefinitionCreator.Create(
                1,
                new SelfCombatTargetingData(),
                new HealCombatEffectData(1f)
            );

            PlayerSimulationState result = _playerSimulationStep.Execute(
                source,
                Pressing(input, PlayerInputButtons.AbilityOne),
                body,
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
                    .WithAbilities(new AbilitySlots(ability, null, null))
            );

            Assert.AreEqual(10u + CombatModeRules.ACTION_DURATION_TICKS, result.CombatModeUntilTick);
            Assert.AreEqual(input.Yaw, result.Movement.Yaw, 0.0001f);
        }

        [Test]
        public void Execute_AbilityThatCannotStart_LeavesTheCameraAlone()
        {
            float3 position = new GroundPositionFinder().At(0.5f, 0.5f);
            PlayerSimulationState source = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = position,
                    Rotation = quaternion.identity,
                    IsGrounded = true
                }
            };
            MovementBody body = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
            InputCommand input = new InputCommand(
                10u,
                float2.zero,
                math.radians(75f),
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.AbilityOne,
                byte.MinValue,
                1
            );

            PlayerSimulationState result = _playerSimulationStep.Execute(
                source,
                input,
                body,
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );

            Assert.AreEqual(0u, result.CombatModeUntilTick);
        }

        [Test]
        public void Execute_AirborneImpulse_KeepsItsHorizontalSpeedAndSpendsLiftOnce()
        {
            const float PUSH = 32f;
            const float LIFT = 32f * 0.12f;

            PlayerSimulationState state = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new GroundPositionFinder().At(0.5f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true,
                    PendingImpulse = new float3(0f, LIFT, PUSH)
                }
            };
            MovementBody body = Body();
            InputCommand input = new InputCommand(1u, float2.zero, 0f, 0f, false);

            PlayerSimulationState first = _playerSimulationStep.Execute(
                state,
                input,
                body,
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );

            Assert.That(first.Movement.IsGrounded, Is.False, "Leap must lift the character off the ground");
            Assert.That(first.Movement.PendingImpulse.y, Is.EqualTo(0f), "Vertical impulse applies once");
            Assert.That(first.Movement.PendingImpulse.z, Is.EqualTo(PUSH), "Horizontal impulse does not decay in air");

            PlayerSimulationState second = _playerSimulationStep.Execute(
                first,
                new InputCommand(2u, float2.zero, 0f, 0f, false),
                body,
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );

            Assert.That(second.Movement.Velocity.z, Is.EqualTo(PUSH).Within(0.001f));
        }

        [Test]
        public void Execute_GroundedImpulse_FadesByItsShare()
        {
            const float PUSH = 20f;

            PlayerSimulationState state = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new GroundPositionFinder().At(0.5f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true,
                    PendingImpulse = new float3(0f, 0f, PUSH)
                }
            };

            PlayerSimulationState result = _playerSimulationStep.Execute(
                state,
                new InputCommand(1u, float2.zero, 0f, 0f, false),
                Body(),
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );

            Assert.That(result.Movement.IsGrounded, Is.True);
            Assert.That(
                result.Movement.PendingImpulse.z,
                Is.EqualTo(PUSH * _world.MovementSettings.KnockbackKeptPerTick).Within(0.001f)
            );
        }

        [Test]
        public void Execute_StaggerStopsVoluntaryMovementAndJump()
        {
            PlayerSimulationState source = StaggeredState();
            source.Movement.Velocity = new float3(SPEED, 0f, SPEED);
            source.Movement.IsJumpRequested = true;
            InputCommand input = new InputCommand(INPUT_TICK, new float2(1f, 1f), 0f, 0f, true);

            PlayerSimulationState result = _playerSimulationStep.Execute(
                source,
                input,
                Body(),
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );

            Assert.That(result.Movement.Position, Is.EqualTo(source.Movement.Position));
            Assert.That(result.Movement.Velocity, Is.EqualTo(float3.zero));
            Assert.That(result.Movement.Direction, Is.EqualTo(float3.zero));
            Assert.That(result.Movement.IsGrounded, Is.True);
            Assert.That(result.Movement.IsJumpRequested, Is.False);
            Assert.That(result.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Stagger));
        }

        [Test]
        public void Execute_StaggerKeepsGravityWhileBlockingAirborneInput()
        {
            const float AIR_HEIGHT = 10f;
            const float FALL_SPEED = -2f;

            PlayerSimulationState source = StaggeredState();
            source.Movement.Position += new float3(0f, AIR_HEIGHT, 0f);
            source.Movement.Velocity = new float3(SPEED, FALL_SPEED, SPEED);
            source.Movement.IsGrounded = false;
            InputCommand input = new InputCommand(INPUT_TICK, new float2(1f, 1f), 0f, 0f, true);

            PlayerSimulationState result = _playerSimulationStep.Execute(
                source,
                input,
                Body(),
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );

            float expectedFallSpeed = FALL_SPEED + _world.MovementSettings.Gravity * SimulationTime.TICK_DELTA;
            Assert.That(result.Movement.Velocity.y, Is.EqualTo(expectedFallSpeed).Within(TOLERANCE));
            Assert.That(result.Movement.Position.y, Is.LessThan(source.Movement.Position.y));
            Assert.That(result.Movement.Position.x, Is.EqualTo(source.Movement.Position.x));
            Assert.That(result.Movement.Position.z, Is.EqualTo(source.Movement.Position.z));
            Assert.That(result.Movement.IsJumpRequested, Is.False);
        }

        [Test]
        public void Execute_StaggerKeepsExternalImpulseAndSpendsItsLiftOnce()
        {
            const float PUSH = 12f;
            const float LIFT = 4f;

            PlayerSimulationState source = StaggeredState();
            source.Movement.PendingImpulse = new float3(PUSH, LIFT, 0f);
            InputCommand input = new InputCommand(INPUT_TICK, new float2(0f, 1f), 0f, 0f, true);

            PlayerSimulationState first = _playerSimulationStep.Execute(
                source,
                input,
                Body(),
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );
            PlayerSimulationState second = _playerSimulationStep.Execute(
                first,
                new InputCommand(INPUT_TICK + 1u, new float2(0f, 1f), 0f, 0f, true),
                Body(),
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );

            float expectedSecondLift = LIFT + _world.MovementSettings.Gravity * SimulationTime.TICK_DELTA;
            Assert.That(first.Movement.Velocity.x, Is.EqualTo(PUSH).Within(TOLERANCE));
            Assert.That(first.Movement.Velocity.y, Is.EqualTo(LIFT).Within(TOLERANCE));
            Assert.That(first.Movement.Position.x, Is.GreaterThan(source.Movement.Position.x));
            Assert.That(first.Movement.Position.z, Is.EqualTo(source.Movement.Position.z));
            Assert.That(first.Movement.PendingImpulse.y, Is.EqualTo(0f));
            Assert.That(first.Movement.PendingImpulse.x, Is.EqualTo(PUSH));
            Assert.That(second.Movement.Velocity.x, Is.EqualTo(PUSH).Within(TOLERANCE));
            Assert.That(second.Movement.Velocity.y, Is.EqualTo(expectedSecondLift).Within(TOLERANCE));
        }

        [Test]
        public void Execute_DeadOwnerFreezesBodyAndConsumesPendingMovement()
        {
            const float AIR_HEIGHT = 10f;

            PlayerSimulationState source = StaggeredState();
            source.Health.IsDead = true;
            source.Movement.Position += new float3(0f, AIR_HEIGHT, 0f);
            source.Movement.Velocity = new float3(SPEED, -JUMP_SPEED, SPEED);
            source.Movement.Direction = new float3(1f, 0f, 0f);
            source.Movement.IsGrounded = false;
            source.Movement.IsJumpRequested = true;
            source.Movement.PendingImpulse = new float3(SPEED, JUMP_SPEED, SPEED);
            InputCommand input = new InputCommand(INPUT_TICK, new float2(1f, 1f), 0f, 0f, true);

            PlayerSimulationState result = _playerSimulationStep.Execute(
                source,
                input,
                Body(),
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );

            Assert.That(result.Movement.Position, Is.EqualTo(source.Movement.Position));
            Assert.That(result.Movement.Velocity, Is.EqualTo(float3.zero));
            Assert.That(result.Movement.Direction, Is.EqualTo(float3.zero));
            Assert.That(result.Movement.IsJumpRequested, Is.False);
            Assert.That(result.Movement.PendingImpulse, Is.EqualTo(float3.zero));
        }

        [Test]
        public void Execute_DodgeBufferedDuringStaggerKeepsTheRequestedForwardDirection()
        {
            PlayerSimulationState source = StaggeredState();
            source.Stamina.Current = new DodgeDefinition().StaminaMax;
            source.CombatModeUntilTick = STAGGER_END_TICK + CombatModeRules.ACTION_DURATION_TICKS;
            InputCommand pressBeforeEnd = new InputCommand(
                STAGGER_END_TICK - 1u,
                new float2(0f, 1f),
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.Dodge,
                byte.MinValue,
                1
            );

            PlayerSimulationState buffered = _playerSimulationStep.Execute(
                source,
                pressBeforeEnd,
                Body(),
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );
            PlayerSimulationState dodging = _playerSimulationStep.Execute(
                buffered,
                new InputCommand(STAGGER_END_TICK, float2.zero, 0f, 0f, false),
                Body(),
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );

            Assert.That(buffered.Movement.Position, Is.EqualTo(source.Movement.Position));
            Assert.That(buffered.Movement.Direction, Is.EqualTo(float3.zero));
            Assert.That(buffered.Movement.Velocity, Is.EqualTo(float3.zero));
            Assert.That(buffered.Combat.BufferedButtons, Is.EqualTo(PlayerInputButtons.Dodge));
            Assert.That(buffered.Combat.BufferedActionYaw, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(dodging.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
            Assert.That(dodging.Combat.Action.ActionStartedAtTick, Is.EqualTo(STAGGER_END_TICK));
            Assert.That(dodging.Combat.Action.LockedYaw, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(dodging.Movement.Position.z, Is.GreaterThan(buffered.Movement.Position.z));
            Assert.That(dodging.Movement.Position.x, Is.EqualTo(buffered.Movement.Position.x).Within(TOLERANCE));
        }

        private PlayerSimulationState Execute(PlayerSimulationState state, InputCommand input, PlayerCombatContent combatContent)
        {
            return _playerSimulationStep.Execute(
                state,
                input,
                Body(),
                _world,
                _world.MovementSettings,
                combatContent
            );
        }

        private PlayerSimulationState StaggeredState()
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new GroundPositionFinder().At(0.5f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                Combat =
                {
                    Action = new CombatActionState
                    {
                        PhaseIndex = (byte)CombatActionPhase.Stagger,
                        PhaseEndsAtTick = STAGGER_END_TICK
                    }
                }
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

        private InputCommand Pressing(InputCommand input, PlayerInputButtons button)
        {
            return new InputCommand(
                input.Tick,
                input.MoveAxis,
                input.Yaw,
                input.Pitch,
                input.IsJumpHeld,
                input.HeldButtons,
                button,
                input.CombatZoom,
                input.RequestId,
                input.ClaimedTick
            );
        }
    }
}
