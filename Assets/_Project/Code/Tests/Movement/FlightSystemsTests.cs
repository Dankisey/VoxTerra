using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class FlightSystemsTests
    {
        private const ushort BAT_SPECIES_ID = 2;
        private const string WOLF_BITE_NAME = "WolfBite";
        private const float HOVER_HEIGHT = 1.5f;
        private const float VERTICAL_SPEED = 3f;
        private const float VERTICAL_ACCELERATION = 12f;
        private const float BODY_RADIUS = 0.2f;
        private const float BODY_HEIGHT = 0.5f;
        private const float TOLERANCE = 0.0001f;
        private const int LONG_STAGGER_TICKS = 60;
        private const int SETTLE_TICKS = 150;
        private const int CEILING_HEIGHT = 14;
        private const float HEIGHT_ABOVE_CEILING = 17f;

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobSpeciesDefinition _species;
        private MobSettings _mobSettings;
        private MobEntityFactory _mobs;
        private Systems _systems;
        private uint _tick;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly FlyingSpawnPlacement _flyingSpawnPlacement;
        private readonly MobSettingsValidator _mobSettingsValidator;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly StrikeVolumeFinder _strikeVolumeFinder;
        private readonly ActionEventRecorder _actionEventRecorder = new ActionEventRecorder(actionEventRulesDependency: new ActionEventRules());
        private readonly ActionEventRules _actionEventRules = new ActionEventRules();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public FlightSystemsTests()
        {
            _bodyHitboxFinder = _testComposition.Get<BodyHitboxFinder>();
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
            _strikeVolumeFinder = _testComposition.Get<StrikeVolumeFinder>();
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _flyingSpawnPlacement = _testComposition.Get<FlyingSpawnPlacement>();
            _mobSettingsValidator = _testComposition.Get<MobSettingsValidator>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            CombatActionDefinition bite = FindBite(_catalog.Definitions);
            _species = _mobSpeciesDefinitionCreator.Create(BAT_SPECIES_ID, bite);
            _species.ApplyBodyForAuthoring(BODY_RADIUS, BODY_HEIGHT);
            _species.ApplyFlightForAuthoring(HOVER_HEIGHT, VERTICAL_SPEED, VERTICAL_ACCELERATION);
            _mobSettings = ScriptableObject.CreateInstance<MobSettings>();
            _mobs = new MobEntityFactory(_world.Contexts, new NetworkIdAllocator(_world.Contexts), _catalog, _mobSettings);

            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_world.Contexts, _catalog,
                characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                windupTrackingDependency: _testComposition.Get<WindupTracking>()
            );
            _systems = new Systems();
            _systems.Add(capabilities);
            _systems.Add(new AdvanceMobActionsSystem(_world.Contexts, _catalog, _mobSettings,
                    characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                    combatActionStateMachineDependency: _combatActionStateMachine,
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    windupTrackingDependency: _testComposition.Get<WindupTracking>(),
                    bodyHitboxFinder: _bodyHitboxFinder,
                    combatHitQuery: _combatHitQuery,
                    strikeVolumeFinder: _strikeVolumeFinder,
                    actionEventRules: _actionEventRules,
                    actionEventRecorder: _actionEventRecorder
                ));
            _systems.Add(capabilities);
            _systems.Add(new ApplyMoveDirectionSystem(_world.Contexts, movementStepDependency: _testComposition.Get<MovementStep>()));
            _systems.Add(new ApplyGravitySystem(_world.Contexts, _world, _world.MovementSettings,
                    flightStepDependency: _testComposition.Get<FlightStep>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    swimStepDependency: _testComposition.Get<SwimStep>(),
                    waterDepthDependency: new WaterDepth()
                ));
            _systems.Add(new MoveWithVoxelCollisionSystem(_world.Contexts, _world, _world.MovementSettings,
                movementBodyReaderDependency: _testComposition.Get<MovementBodyReader>(),
                stepUpRulesDependency: _testComposition.Get<StepUpRules>(),
                swimStepDependency: _testComposition.Get<SwimStep>(),
                waterDepthDependency: new WaterDepth()
            ));
            _systems.Add(new MarkGroundedSystem(_world.Contexts, _world));
            _systems.Initialize();
            _tick = 100u;
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _world.Dispose();
            Object.DestroyImmediate(_mobSettings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void FlyingFactory_RaisesFeetAndKeepsTheOriginalFlightHeight()
        {
            float3 surfaceFeet = new GroundPositionFinder().At(0f, 0f);
            GameEntity bat = _mobs.Create(_species, new MobSpawn(surfaceFeet, 0f).WithHome());
            float wantedHeight = surfaceFeet.y + HOVER_HEIGHT;

            Assert.That(bat.position.Value.y, Is.EqualTo(wantedHeight));
            Assert.That(bat.mobHome.Value.y, Is.EqualTo(wantedHeight));
            Assert.That(bat.flight.TargetHeight, Is.EqualTo(wantedHeight));
            Assert.That(bat.flight.VerticalSpeed, Is.EqualTo(VERTICAL_SPEED));
            Assert.That(bat.flight.VerticalAcceleration, Is.EqualTo(VERTICAL_ACCELERATION));
        }

        [Test]
        public void FlyingMob_HoldsItsHeightWithoutGroundContactOrDrift()
        {
            GameEntity bat = CreateBat();
            float3 originalPosition = bat.position.Value;

            RunTicks(SETTLE_TICKS);

            Assert.That(bat.position.Value, Is.EqualTo(originalPosition));
            Assert.That(bat.velocity.Value, Is.EqualTo(float3.zero));
            Assert.That(bat.isGrounded, Is.False);
        }

        [Test]
        public void StaggeredFlyingMob_FallsAndRemainsOnTheGroundUntilItsPhaseEnds()
        {
            GameEntity bat = CreateBat();
            float originalHeight = bat.flight.TargetHeight;
            Stagger(bat, LONG_STAGGER_TICKS);

            RunTicks(1);

            float firstFallSpeed = _world.MovementSettings.Gravity * SimulationTime.TICK_DELTA;
            Assert.That(bat.velocity.Value.y, Is.EqualTo(firstFallSpeed).Within(TOLERANCE));
            Assert.That(bat.position.Value.y, Is.LessThan(originalHeight));

            RunTicks(LONG_STAGGER_TICKS - 1);

            Assert.That(bat.isGrounded, Is.True);
            Assert.That(bat.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(bat.velocity.Value, Is.EqualTo(float3.zero));
            Assert.That(bat.isCanMove, Is.False);
            Assert.That(bat.flight.TargetHeight, Is.EqualTo(originalHeight));
        }

        [Test]
        public void Flight_ResumesFromGroundExactlyAtStaggerExpiryAndStopsAtItsOriginalHeight()
        {
            GameEntity bat = CreateBat();
            Stagger(bat, LONG_STAGGER_TICKS);
            uint endsAtTick = bat.combatActionState.Value.PhaseEndsAtTick;
            RunTicks(LONG_STAGGER_TICKS);

            Assert.That(_tick, Is.EqualTo(endsAtTick - 1u));
            Assert.That(bat.isGrounded, Is.True);

            RunTicks(1);

            Assert.That(_tick, Is.EqualTo(endsAtTick));
            Assert.That(bat.isCanMove, Is.True);
            Assert.That(bat.velocity.Value.y, Is.GreaterThan(0f));
            Assert.That(bat.position.Value.y, Is.GreaterThan(MovementTestWorld.GROUND_HEIGHT));
            Assert.That(bat.isGrounded, Is.True);

            RunTicks(1);

            Assert.That(bat.isGrounded, Is.False);

            RunTicks(SETTLE_TICKS);
            float settledHeight = bat.position.Value.y;
            RunTicks(SETTLE_TICKS);

            Assert.That(settledHeight, Is.EqualTo(bat.flight.TargetHeight).Within(TOLERANCE));
            Assert.That(bat.position.Value.y, Is.EqualTo(settledHeight));
            Assert.That(bat.velocity.Value.y, Is.Zero);
        }

        [Test]
        public void ShortStagger_ReleasesDownwardVelocityWithoutAddingAnotherGravityStep()
        {
            const int SHORT_STAGGER_TICKS = 3;
            GameEntity bat = CreateBat();
            Stagger(bat, SHORT_STAGGER_TICKS);
            RunTicks(SHORT_STAGGER_TICKS);
            float fallingSpeed = bat.velocity.Value.y;

            RunTicks(1);

            float expectedSpeed = fallingSpeed + VERTICAL_ACCELERATION * SimulationTime.TICK_DELTA;
            Assert.That(bat.velocity.Value.y, Is.EqualTo(expectedSpeed).Within(TOLERANCE));

            RunTicks(SETTLE_TICKS);

            Assert.That(bat.position.Value.y, Is.EqualTo(bat.flight.TargetHeight).Within(TOLERANCE));
            Assert.That(bat.velocity.Value.y, Is.Zero);
        }

        [Test]
        public void RepeatedStagger_DoesNotReplaceTheOriginalFlightHeightWithTheGround()
        {
            GameEntity bat = CreateBat();
            float originalHeight = bat.flight.TargetHeight;
            Stagger(bat, LONG_STAGGER_TICKS);
            RunTicks(LONG_STAGGER_TICKS + 5);
            Stagger(bat, LONG_STAGGER_TICKS);
            RunTicks(LONG_STAGGER_TICKS + SETTLE_TICKS);

            Assert.That(bat.flight.TargetHeight, Is.EqualTo(originalHeight));
            Assert.That(bat.mobHome.Value.y, Is.EqualTo(originalHeight));
            Assert.That(bat.position.Value.y, Is.EqualTo(originalHeight).Within(TOLERANCE));
        }

        [Test]
        public void Flight_CannotPassThroughACeilingToReachAnUnblockedTargetAboveIt()
        {
            PlaceCeiling();
            GameEntity bat = CreateBat();
            bat.ReplaceFlight(HEIGHT_ABOVE_CEILING, VERTICAL_SPEED, VERTICAL_ACCELERATION);

            RunTicks(SETTLE_TICKS);

            float topOfBody = bat.position.Value.y + BODY_HEIGHT;
            Assert.That(topOfBody, Is.EqualTo(CEILING_HEIGHT).Within(TOLERANCE));
            Assert.That(bat.position.Value.y, Is.LessThan(bat.flight.TargetHeight));
            Assert.That(bat.velocity.Value.y, Is.Zero);
            Assert.That(default(VoxelBox).IsBlocked(_world, bat.position.Value, BODY_RADIUS, BODY_HEIGHT, out _, out _), Is.False);
        }

        [Test]
        public void FlyingSpawn_SweepsFromTheSurfaceAndCannotJumpThroughARoof()
        {
            PlaceCeiling();
            MovementBody body = new MovementBody { Radius = BODY_RADIUS, Height = BODY_HEIGHT };
            float3 surfaceFeet = new GroundPositionFinder().At(0f, 0f);
            float3 safeFeet = _flyingSpawnPlacement.FindAtHeight(surfaceFeet, HEIGHT_ABOVE_CEILING, body, _world, _world.MovementSettings);

            Assert.That(safeFeet.y + BODY_HEIGHT, Is.EqualTo(CEILING_HEIGHT).Within(TOLERANCE));
            Assert.That(default(VoxelBox).IsBlocked(_world, safeFeet, BODY_RADIUS, BODY_HEIGHT, out _, out _), Is.False);
            Assert.That(
                default(VoxelBox).IsBlocked(_world, new float3(0f, HEIGHT_ABOVE_CEILING, 0f), BODY_RADIUS, BODY_HEIGHT, out _, out _), Is.False);
        }

        [Test]
        public void GroundMobFactory_KeepsItsSurfaceFeetAndDoesNotAcquireFlight()
        {
            MobSpeciesDefinition groundSpecies = _mobSpeciesDefinitionCreator.Create(1, _species.Attacks[0].Action);

            try
            {
                float3 feet = new GroundPositionFinder().At(0f, 0f);
                GameEntity groundMob = _mobs.Create(groundSpecies, new MobSpawn(feet, 0f).WithHome());
                RunTicks(SETTLE_TICKS);

                Assert.That(groundMob.position.Value, Is.EqualTo(feet));
                Assert.That(groundMob.hasFlight, Is.False);
                Assert.That(groundMob.isGrounded, Is.True);
                Assert.That(groundMob.velocity.Value, Is.EqualTo(float3.zero));
            }
            finally
            {
                Object.DestroyImmediate(groundSpecies);
            }
        }

        [Test]
        public void DeadFlyingMob_RemainsFrozenWithoutLiftOrGravity()
        {
            GameEntity bat = CreateBat();
            bat.isDead = true;
            bat.ReplaceVelocity(new float3(0f, -VERTICAL_SPEED, 0f));
            float3 originalPosition = bat.position.Value;

            RunTicks(SETTLE_TICKS);

            Assert.That(bat.position.Value, Is.EqualTo(originalPosition));
            Assert.That(bat.velocity.Value, Is.EqualTo(float3.zero));
            Assert.That(bat.isAlive, Is.False);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidFlightSettings_RejectTheSpeciesBeforeServerStartup(float invalid)
        {
            _species.ApplyFlightForAuthoring(invalid, invalid, invalid);
            MobSettings settings = ScriptableObject.CreateInstance<MobSettings>();

            try
            {
                settings.AddSpeciesForAuthoring(_species);
                List<string> errors = new List<string>();

                Assert.That(_mobSettingsValidator.TryValidate(settings, _catalog.Definitions, errors), Is.False);
                Assert.That(errors, Has.Some.Contains("flight spawn height"));
                Assert.That(errors, Has.Some.Contains("vertical flight speed"));
                Assert.That(errors, Has.Some.Contains("vertical flight acceleration"));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        private GameEntity CreateBat()
        {
            return _mobs.Create(_species, new MobSpawn(new GroundPositionFinder().At(0f, 0f), 0f).WithHome());
        }

        private void Stagger(GameEntity bat, int ticks)
        {
            bat.ReplaceCombatActionState(_combatActionStateMachine.Staggered(bat.combatActionState.Value, _tick + 1u, ticks));
        }

        private void RunTicks(int count)
        {
            for (int index = 0; index < count; index++)
            {
                _tick++;
                _world.Game.ReplaceSimulationTick((int)_tick);
                _systems.Execute();
                _systems.Cleanup();
            }
        }

        private void PlaceCeiling()
        {
            _world.PlaceBlocksInBox(new int3(-2, CEILING_HEIGHT, -2), new int3(2, CEILING_HEIGHT, 2), BlockType.Stone);
        }

        private CombatActionDefinition FindBite(CombatCatalogData definitions)
        {
            foreach (CombatActionDefinition action in definitions.Actions)
            {
                bool isBite = action != null && action.name == WOLF_BITE_NAME;

                if (isBite)
                    return action;
            }

            Assert.Fail("Baseline has no WolfBite action");

            return null;
        }
    }
}
