using System;
using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.Net.Prediction;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Validation;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class PredictedProjectileBuilderTests
    {
        private const uint SOURCE_ID = 101u;
        private const uint ACTION_INSTANCE = 7u;
        private const uint FIRING_TICK = 40u;
        private const uint BOW_STARTED_AT = 10u;
        private const uint LOCAL_TICK_OFFSET = 100u;
        private const float BODY_RADIUS = 0.4f;
        private const float BODY_HEIGHT = CharacterRigConstants.SHAPE_HEIGHT;
        private const float LOCKED_YAW = 0.1f;
        private const float AIM_YAW = 0.3f;
        private const float AIM_PITCH = 0.05f;
        private const float AIM_DISTANCE = 8f;
        private const float HEAL = 1f;
        private const float MIN_CHARGED_SPEED = 40f;
        private const float MAX_CHARGED_SPEED = 60f;
        private const float MIN_DAMAGE_MULTIPLIER = 0.5f;
        private const float MAX_DAMAGE_MULTIPLIER = 1f;
        private const float EPSILON = 0.0001f;

        private readonly HashSet<CombatDefinition> _owned = new HashSet<CombatDefinition>();
        private readonly List<ProjectileVisualMessage> _messages = new List<ProjectileVisualMessage>();
        private readonly float3 _feet = new float3(1f, 3f, 2f);
        private CombatCatalog _catalog;
        private BridgeCombatContent _content;
        private AbilitySlots _abilities;
        private AbilityDefinition _ability;
        private ProjectileDefinition _knife;
        private ProjectileDefinition _arrow;
        private CombatActionDefinition _bowShot;
        private TestWorld _world;
        private MovementBody _body;
        private PredictedProjectileBuilder _builder;
        private readonly ActionInputRules _actionInputRules;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly CombatEffectModules _combatEffectModules;
        private readonly LookDirection _lookDirection;
        private readonly ProjectileFall _projectileFall;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;
        private readonly ProjectilePredictionKey _projectilePredictionKey;
        private readonly CombatReferenceValidator _combatReferenceValidator;
        private readonly KnockbackDirectionFinder _knockbackDirectionFinder;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PredictedProjectileBuilderTests()
        {
            _combatReferenceValidator = _testComposition.Get<CombatReferenceValidator>();
            _knockbackDirectionFinder = _testComposition.Get<KnockbackDirectionFinder>();
            _actionInputRules = _testComposition.Get<ActionInputRules>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _combatEffectModules = _testComposition.Get<CombatEffectModules>();
            _lookDirection = _testComposition.Get<LookDirection>();
            _projectileFall = _testComposition.Get<ProjectileFall>();
            _projectileLaunchCreator = _testComposition.Get<ProjectileLaunchCreator>();
            _projectilePredictionKey = _testComposition.Get<ProjectilePredictionKey>();
        }

        [SetUp]
        public void SetUp()
        {
            CombatCatalogData baseline = _combatCatalogDefaults.CreateBaseline();
            Own(baseline.Abilities);
            Own(baseline.Actions);
            Own(baseline.Statuses);
            Own(baseline.Stats);
            Own(baseline.DamageTypes);
            Own(baseline.Weapons);
            Own(baseline.Projectiles);
            Own(baseline.Zones);
            Own(baseline.EffectSets);
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(baseline);
            _content = new BridgeCombatContent(_catalog);
            _ability = baseline.AbilityById(CombatContentIds.Actions.Abilities.KNIFE_THROW);
            _knife = baseline.ProjectileById(CombatContentIds.Projectiles.KNIFE);
            _arrow = baseline.ProjectileById(CombatContentIds.Projectiles.ARROW);
            _bowShot = _content.Bow.Shot;
            _abilities = new AbilitySlots(_ability, null, null);
            _world = new TestWorld();
            _body = new MovementBody { Radius = BODY_RADIUS, Height = BODY_HEIGHT };
            _builder = new PredictedProjectileBuilder(_combatEffectModules, actionTriggerClockDependency: _testComposition.Get<ActionTriggerClock>(), playerPlayingActionDependency: _testComposition.Get<PlayerPlayingAction>(), projectilePredictionKeyDependency: _projectilePredictionKey, projectileFall: _projectileFall);
            _messages.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);

            foreach (CombatDefinition definition in _owned)
                Object.DestroyImmediate(definition);

            _owned.Clear();
            _messages.Clear();
        }

        [Test]
        public void OrdinaryLaunch_UsesTheServerFormulaPostStepFeetAndClaimedTick()
        {
            PlayerSimulationState state = AbilityState();
            InputCommand input = Command(FIRING_TICK);
            CombatTargetingData targeting = _ability.Instructions[0].Targeting;
            bool isExpected = _projectileLaunchCreator.TryOfAction(
                _world, _content.Aim, targeting, _knife, _feet, BODY_HEIGHT, LOCKED_YAW, input, out ProjectileLaunch expected
            );

            Build(state, input);

            Assert.That(isExpected, Is.True);
            Assert.That(input.Tick, Is.Not.EqualTo(input.ClaimedTick));
            Assert.That(_messages.Count, Is.EqualTo(1));
            AssertMessage(_messages[0], _knife, expected, ACTION_INSTANCE, 0);
            Assert.That(math.length((float3)_messages[0].Velocity), Is.EqualTo(_knife.Speed).Within(EPSILON));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void ChargedLaunch_UsesReleaseChargeForVelocityAndStraightTicks(int chargeStep)
        {
            ChargeHoldRuleData charge = _actionInputRules.ChargeOf(_bowShot);
            int heldTicks = charge.MinChargeTicks + (charge.MaxChargeTicks - charge.MinChargeTicks) * chargeStep / 2;
            uint releasedAt = BOW_STARTED_AT + (uint)heldTicks;
            PlayerSimulationState state = BowState(releasedAt);
            InputCommand input = Command(releasedAt);
            ChargedShotCombatEffectData shot = ArrowShot();
            float fraction = chargeStep * 0.5f;
            ProjectileLaunch expected = _projectileLaunchCreator.OfChargedShot(_world, _content.Aim, shot, fraction, _feet, BODY_HEIGHT, input);

            Build(state, input);

            Assert.That(_messages.Count, Is.EqualTo(1));
            AssertMessage(_messages[0], _arrow, expected, ACTION_INSTANCE, 0);
            float expectedSpeed = math.lerp(shot.MinSpeed, shot.MaxSpeed, fraction);
            Assert.That(math.length((float3)_messages[0].Velocity), Is.EqualTo(expectedSpeed).Within(EPSILON));
            Assert.That(_messages[0].StraightTicks, Is.GreaterThan(0));
        }

        [Test]
        public void OrdinalsSpanFiringInstructionsAndIgnoreOtherEffectsMissingProjectilesAndNullInstructions()
        {
            CombatTargetingData targeting = new DirectionCombatTargetingData(AIM_DISTANCE);
            _ability.WithInstructions(new ActionInstructionData[]
            {
                null,
                new ActionInstructionData(
                    new PhaseDelayActionTriggerData(ActionTriggerPhase.Windup, 0),
                    targeting,
                    new SpawnProjectileCombatEffectData(_arrow)
                ),
                AtActive(targeting,
                    new HealCombatEffectData(HEAL),
                    null,
                    new SpawnProjectileCombatEffectData(null),
                    new ChargedShotCombatEffectData(null, MIN_CHARGED_SPEED, MAX_CHARGED_SPEED, MIN_DAMAGE_MULTIPLIER, MAX_DAMAGE_MULTIPLIER),
                    new SpawnProjectileCombatEffectData(_knife)
                ),
                AtActive(targeting, new SpawnProjectileCombatEffectData(_arrow))
            });

            Build(AbilityState(), Command(FIRING_TICK));

            Assert.That(_messages.Count, Is.EqualTo(2));
            Assert.That(_messages[0].DefinitionId, Is.EqualTo(_knife.Id));
            Assert.That(_messages[0].PredictionKey, Is.EqualTo(_projectilePredictionKey.OfAction(ACTION_INSTANCE, 0)));
            Assert.That(_messages[1].DefinitionId, Is.EqualTo(_arrow.Id));
            Assert.That(_messages[1].PredictionKey, Is.EqualTo(_projectilePredictionKey.OfAction(ACTION_INSTANCE, 1)));
        }

        [Test]
        public void UnpredictableAimedTargetLaunchStillConsumesItsProjectileOrdinal()
        {
            _ability.WithInstructions(
                AtActive(new AimedTargetCombatTargetingData(AIM_DISTANCE), new SpawnProjectileCombatEffectData(_knife)),
                AtActive(new DirectionCombatTargetingData(AIM_DISTANCE), new SpawnProjectileCombatEffectData(_arrow))
            );

            Build(AbilityState(), Command(FIRING_TICK));

            Assert.That(_messages.Count, Is.EqualTo(1));
            Assert.That(_messages[0].DefinitionId, Is.EqualTo(_arrow.Id));
            Assert.That(_messages[0].PredictionKey, Is.EqualTo(_projectilePredictionKey.OfAction(ACTION_INSTANCE, 1)));
        }

        [TestCase(0u)]
        [TestCase(ACTION_INSTANCE)]
        public void ReplayingABuiltInstanceClearsTheOutputAndANewInstanceBuildsAgain(uint instance)
        {
            PlayerSimulationState state = AbilityState();
            state.Combat.Action.ActionInstanceId = instance;
            InputCommand input = Command(FIRING_TICK);

            Build(state, input);
            Assert.That(_messages.Count, Is.EqualTo(1));
            Assert.That(_messages[0].PredictionKey, Is.EqualTo(_projectilePredictionKey.OfAction(instance, 0)));

            Build(state, input);
            Assert.That(_messages, Is.Empty);

            state.Combat.Action.ActionInstanceId = instance + 1u;
            Build(state, input);
            Assert.That(_messages.Count, Is.EqualTo(1));
            Assert.That(_messages[0].PredictionKey, Is.EqualTo(_projectilePredictionKey.OfAction(instance + 1u, 0)));
        }

        [Test]
        public void ANonFiringBuildDoesNotPreventTheSameInstanceFromFiringLater()
        {
            PlayerSimulationState state = AbilityState();

            Build(state, Command(FIRING_TICK - 1u));
            Assert.That(_messages, Is.Empty);

            Build(state, Command(FIRING_TICK));
            Assert.That(_messages.Count, Is.EqualTo(1));
        }

        [Test]
        public void DrawingDoesNotBuildButReleasingTheSameBowInstanceDoes()
        {
            ChargeHoldRuleData charge = _actionInputRules.ChargeOf(_bowShot);
            uint releasedAt = BOW_STARTED_AT + (uint)charge.MaxChargeTicks;
            PlayerSimulationState state = BowState(releasedAt);
            state.Combat.Action.PhaseIndex = (byte)CombatActionPhase.Draw;

            Build(state, Command(releasedAt));
            Assert.That(_messages, Is.Empty);

            state.Combat.Action.PhaseIndex = (byte)CombatActionPhase.Release;
            Build(state, Command(releasedAt));
            Assert.That(_messages.Count, Is.EqualTo(1));
        }

        [Test]
        public void MissingPlayingActionOrOnlyMissingInstructionsProducesNoMessages()
        {
            _messages.Add(default);
            Build(default, Command(FIRING_TICK));
            Assert.That(_messages, Is.Empty);
            _ability.WithInstructions(new ActionInstructionData[] { null });

            Build(AbilityState(), Command(FIRING_TICK));

            Assert.That(_messages, Is.Empty);
        }

        [Test]
        public void AnInjectedModulePredictsANewEffectTypeWithoutBuilderKnowledgeOfThatType()
        {
            _builder = new PredictedProjectileBuilder(new CombatEffectModules(modules: new CombatEffectModule[] { new TestProjectileModule() }), actionTriggerClockDependency: _testComposition.Get<ActionTriggerClock>(), playerPlayingActionDependency: _testComposition.Get<PlayerPlayingAction>(), projectilePredictionKeyDependency: _projectilePredictionKey, projectileFall: _projectileFall);
            _ability.WithInstructions(AtActive(new DirectionCombatTargetingData(AIM_DISTANCE), new TestProjectileEffect(_arrow)));
            PlayerSimulationState state = AbilityState();
            InputCommand input = Command(FIRING_TICK);
            float3 origin = _feet + new float3(0f, BODY_HEIGHT, 0f);
            ProjectileLaunch expected = _projectileLaunchCreator.Toward(
                origin,
                input.AimPoint, _lookDirection.Of(input.Yaw, input.Pitch),
                _arrow.Speed * TestProjectileModule.SPEED_MULTIPLIER
            );

            Build(state, input);

            Assert.That(_messages.Count, Is.EqualTo(1));
            AssertMessage(_messages[0], _arrow, expected, ACTION_INSTANCE, 0);
            Assert.That(math.length((float3)_messages[0].Velocity), Is.EqualTo(_arrow.Speed * TestProjectileModule.SPEED_MULTIPLIER).Within(EPSILON));
        }

        [Test]
        public void NonProjectileModulesKeepBothOptionalCapabilitiesDisabled()
        {
            HealCombatEffectData effect = new HealCombatEffectData(HEAL);
            Assert.That(_combatEffectModules.TryGet(effect.GetType(), out CombatEffectModule module), Is.True);
            ProjectilePredictionContext context = PredictionContext();

            Assert.That(module.TryGetProjectile(effect, out ProjectileDefinition projectile), Is.False);
            Assert.That(projectile, Is.Null);
            Assert.That(module.TryPredictLaunch(effect, context, out ProjectileLaunch launch), Is.False);
            Assert.That(launch.Position, Is.EqualTo(float3.zero));
            Assert.That(launch.Velocity, Is.EqualTo(float3.zero));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MissingProjectileDisablesBothCapabilitiesWithoutReadingThePredictionContext(bool isCharged)
        {
            CombatEffectData effect = isCharged
                ? (CombatEffectData)new ChargedShotCombatEffectData(null, MIN_CHARGED_SPEED, MAX_CHARGED_SPEED, MIN_DAMAGE_MULTIPLIER, MAX_DAMAGE_MULTIPLIER)
                : new SpawnProjectileCombatEffectData(null);
            Assert.That(_combatEffectModules.TryGet(effect.GetType(), out CombatEffectModule module), Is.True);

            Assert.That(module.TryGetProjectile(effect, out ProjectileDefinition projectile), Is.False);
            Assert.That(projectile, Is.Null);
            Assert.That(module.TryPredictLaunch(effect, default, out ProjectileLaunch launch), Is.False);
            Assert.That(launch.Position, Is.EqualTo(float3.zero));
            Assert.That(launch.Velocity, Is.EqualTo(float3.zero));
        }

        [Test]
        public void UnknownEffectsAreIgnoredWithoutConsumingAProjectileOrdinal()
        {
            _ability.WithInstructions(AtActive(
                new DirectionCombatTargetingData(AIM_DISTANCE),
                new UnknownEffect(),
                new SpawnProjectileCombatEffectData(_knife)
            ));

            Build(AbilityState(), Command(FIRING_TICK));

            Assert.That(_messages.Count, Is.EqualTo(1));
            Assert.That(_messages[0].DefinitionId, Is.EqualTo(_knife.Id));
            Assert.That(_messages[0].PredictionKey, Is.EqualTo(_projectilePredictionKey.OfAction(ACTION_INSTANCE, 0)));
        }

        [Test]
        public void AnUnpredictableAttemptDoesNotConsumeTheInstanceDeduplicationRecord()
        {
            PlayerSimulationState state = AbilityState();
            InputCommand input = Command(FIRING_TICK);
            _ability.WithInstructions(AtActive(new AimedTargetCombatTargetingData(AIM_DISTANCE), new SpawnProjectileCombatEffectData(_knife)));

            Build(state, input);
            Assert.That(_messages, Is.Empty);
            _ability.WithInstructions(AtActive(new DirectionCombatTargetingData(AIM_DISTANCE), new SpawnProjectileCombatEffectData(_knife)));

            Build(state, input);

            Assert.That(_messages.Count, Is.EqualTo(1));
            Assert.That(_messages[0].PredictionKey, Is.EqualTo(_projectilePredictionKey.OfAction(ACTION_INSTANCE, 0)));
        }

        private void Build(PlayerSimulationState state, InputCommand input)
        {
            _builder.Build(state, input, _world, _content, _body, _abilities, SOURCE_ID, _messages);
        }

        private ProjectilePredictionContext PredictionContext()
        {
            return new ProjectilePredictionContext(
                _world,
                _content.Aim,
                _ability,
                AbilityState().Combat.Action,
                _ability.Instructions[0].Targeting,
                _feet,
                BODY_HEIGHT,
                Command(FIRING_TICK)
            );
        }

        private PlayerSimulationState AbilityState()
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState { Position = _feet },
                Combat =
                {
                    Action = new CombatActionState
                    {
                        ActionId = (ushort)CombatActionId.Ability,
                        DefinitionId = _ability.Id,
                        ActionInstanceId = ACTION_INSTANCE,
                        ActionStartedAtTick = FIRING_TICK - (uint)_ability.WindupTicks,
                        PhaseIndex = (byte)CombatActionPhase.Active,
                        PhaseStartedAtTick = FIRING_TICK,
                        PhaseEndsAtTick = FIRING_TICK + (uint)_ability.ActiveTicks,
                        LockedYaw = LOCKED_YAW
                    }
                }
            };
        }

        private PlayerSimulationState BowState(uint releasedAt)
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState { Position = _feet },
                Combat =
                {
                    Action = new CombatActionState
                    {
                        ActionId = (ushort)CombatActionId.Bow,
                        DefinitionId = _bowShot.Id,
                        ActionInstanceId = ACTION_INSTANCE,
                        ActionStartedAtTick = BOW_STARTED_AT,
                        ReleasedAtTick = releasedAt,
                        PhaseIndex = (byte)CombatActionPhase.Release,
                        PhaseStartedAtTick = releasedAt,
                        PhaseEndsAtTick = releasedAt + (uint)_bowShot.ActiveTicks,
                        LockedYaw = LOCKED_YAW
                    }
                }
            };
        }

        private InputCommand Command(uint claimedTick)
        {
            float3 camera = _feet + new float3(0.75f, 1.48f, -2f);
            float3 point = camera + _lookDirection.Of(AIM_YAW, AIM_PITCH) * AIM_DISTANCE;

            return new InputCommand
            {
                Tick = claimedTick + LOCAL_TICK_OFFSET,
                ClaimedTick = claimedTick,
                Yaw = AIM_YAW,
                Pitch = AIM_PITCH,
                CameraPosition = camera,
                AimPoint = point
            };
        }

        private ActionInstructionData AtActive(CombatTargetingData targeting, params CombatEffectData[] effects)
        {
            return new ActionInstructionData(new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, 0), targeting, effects);
        }

        private ChargedShotCombatEffectData ArrowShot()
        {
            foreach (ActionInstructionData instruction in _bowShot.Instructions)
            {
                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is ChargedShotCombatEffectData shot)
                        return shot;
                }
            }

            Assert.Fail("The bow fixture has no charged shot.");

            return null;
        }

        private void AssertMessage(ProjectileVisualMessage message, ProjectileDefinition projectile, ProjectileLaunch expected, uint instance, int ordinal)
        {
            Assert.That(message.SourceNetworkId, Is.EqualTo(SOURCE_ID));
            Assert.That(message.PredictionKey, Is.EqualTo(_projectilePredictionKey.OfAction(instance, ordinal)));
            Assert.That(message.DefinitionId, Is.EqualTo(projectile.Id));
            Assert.That(math.distance((float3)message.Position, expected.Position), Is.LessThan(EPSILON));
            Assert.That(math.distance((float3)message.Velocity, expected.Velocity), Is.LessThan(EPSILON));
            Assert.That(message.Gravity, Is.EqualTo(projectile.Gravity));
            Assert.That(message.LifetimeSeconds, Is.EqualTo(projectile.LifetimeTicks * SimulationTime.TICK_DELTA));
            Assert.That(message.StartsAtContact, Is.False);
            int straightTicks = _projectileFall.StraightTicksOf(projectile, math.length(expected.Velocity));
            Assert.That(message.StraightTicks, Is.EqualTo(straightTicks));
        }

        private void Own(IEnumerable<CombatDefinition> definitions)
        {
            foreach (CombatDefinition definition in definitions)
                _owned.Add(definition);
        }

        [Serializable]
        private sealed class TestProjectileEffect : CombatEffectData
        {
            public readonly ProjectileDefinition Projectile;

            public TestProjectileEffect(ProjectileDefinition projectile)
            {
                Projectile = projectile;
            }
        }

        [Serializable]
        private sealed class UnknownEffect : CombatEffectData
        {
        }

        private sealed class TestProjectileModule : CombatEffectModule<TestProjectileEffect>
        {
            public const float SPEED_MULTIPLIER = 2f;

            private const byte HASH_TAG = 200;
            private readonly LookDirection _lookDirection;
            private readonly ProjectileLaunchCreator _projectileLaunchCreator;
            private readonly AuthoringComposition _testComposition = new AuthoringComposition();
            public TestProjectileModule()
            {
                _lookDirection = _testComposition.Get<LookDirection>();
                _projectileLaunchCreator = _testComposition.Get<ProjectileLaunchCreator>();
            }

            public override byte HashTag => HASH_TAG;
            public override CombatEffectRequestKind RequestKind => CombatEffectRequestKind.Batch;

            protected override void Validate(TestProjectileEffect effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
            {
            }

            protected override void WriteFields(CombatContentHashWriter writer, TestProjectileEffect effect)
            {
                writer.AddDefinition(effect.Projectile);
            }

            protected override void EmitRequest(GameContext game, TestProjectileEffect effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
            {
                throw new NotSupportedException("This test module only predicts launches.");
            }

            protected override bool TryGetProjectile(TestProjectileEffect effect, out ProjectileDefinition projectile)
            {
                projectile = effect.Projectile;

                return projectile != null;
            }

            protected override bool TryPredictLaunch(TestProjectileEffect effect, in ProjectilePredictionContext context, out ProjectileLaunch launch)
            {
                float3 origin = context.Feet + new float3(0f, context.BodyHeight, 0f);
                launch = _projectileLaunchCreator.Toward(
                    origin,
                    context.Input.AimPoint, _lookDirection.Of(context.Input.Yaw, context.Input.Pitch),
                    effect.Projectile.Speed * SPEED_MULTIPLIER
                );

                return true;
            }
        }

        private sealed class TestWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition)
            {
                return BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return false;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}