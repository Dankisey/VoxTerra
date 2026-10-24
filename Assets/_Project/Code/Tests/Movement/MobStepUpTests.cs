using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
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
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class MobStepUpTests
    {
        private const ushort WOLF_SPECIES_ID = 1;
        private const string WOLF_BITE_NAME = "WolfBite";
        private const int STEP_X = 2;
        private const int WALK_TICKS = 45;
        private const int SETTLE_TICKS = 30;
        private const float TOLERANCE = 0.0001f;
        private const float PAST_THE_STEP_X = 2.2f;
        private const float SHORT_OF_THE_STEP_X = 2f;
        private const int PLATEAU_LENGTH = 12;

        private readonly float3 _towardTheStep = new float3(1f, 0f, 0f);

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobSpeciesDefinition _species;
        private MobSettings _mobSettings;
        private MobEntityFactory _mobs;
        private Systems _systems;
        private uint _tick;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly StrikeVolumeFinder _strikeVolumeFinder;
        private readonly ActionEventRecorder _actionEventRecorder = new ActionEventRecorder(actionEventRulesDependency: new ActionEventRules());
        private readonly ActionEventRules _actionEventRules = new ActionEventRules();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobStepUpTests()
        {
            _bodyHitboxFinder = _testComposition.Get<BodyHitboxFinder>();
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
            _strikeVolumeFinder = _testComposition.Get<StrikeVolumeFinder>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _species = _mobSpeciesDefinitionCreator.Create(WOLF_SPECIES_ID, FindBite(_catalog.Definitions));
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
                    combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(),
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
                    movementBodyReaderDependency: _testComposition.Get<MovementBodyReader>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    stepUpRulesDependency: _testComposition.Get<StepUpRules>(),
                    swimStepDependency: _testComposition.Get<SwimStep>(),
                    waterDepthDependency: new WaterDepth()
                ));
            _systems.Add(new MoveWithVoxelCollisionSystem(_world.Contexts, _world, _world.MovementSettings, movementStepDependency: _testComposition.Get<MovementStep>()));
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
        public void GroundMob_WalksUpAOneBlockStepWithoutJumping()
        {
            PlaceStep(1);
            GameEntity wolf = CreateWalkingWolf();

            RunTicks(WALK_TICKS);

            Assert.That(wolf.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT + 1f).Within(TOLERANCE));
            Assert.That(wolf.position.Value.x, Is.GreaterThan(PAST_THE_STEP_X));
            Assert.That(wolf.isGrounded, Is.True);
        }

        [Test]
        public void StepUp_RisesNoFasterThanTheStepSpeedAndNeverAboveTheStep()
        {
            PlaceStep(1);
            GameEntity wolf = CreateWalkingWolf();
            float largestRise = 0f;
            float highestFeet = wolf.position.Value.y;

            for (int index = 0; index < WALK_TICKS; index++)
            {
                float heightBefore = wolf.position.Value.y;
                RunTicks(1);
                largestRise = math.max(largestRise, wolf.position.Value.y - heightBefore);
                highestFeet = math.max(highestFeet, wolf.position.Value.y);
            }

            float riseLimit = _species.StepSpeed * SimulationTime.TICK_DELTA;
            Assert.That(largestRise, Is.GreaterThan(0f));
            Assert.That(largestRise, Is.LessThanOrEqualTo(riseLimit + TOLERANCE), "Rise must not teleport");
            Assert.That(highestFeet, Is.LessThanOrEqualTo(MovementTestWorld.GROUND_HEIGHT + 1f + TOLERANCE), "No overshoot above the step");
        }

        [Test]
        public void StepUp_DoesNotBounceAboveTheLedge()
        {
            PlaceStep(1);
            GameEntity wolf = CreateWalkingWolf();
            RunTicks(WALK_TICKS);
            wolf.ReplaceDirection(float3.zero);

            RunTicks(SETTLE_TICKS);

            Assert.That(wolf.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT + 1f).Within(TOLERANCE));
            Assert.That(wolf.velocity.Value.y, Is.EqualTo(0f));
        }

        [Test]
        public void WallTallerThanTheStep_StopsTheMob()
        {
            PlaceStep(2);
            GameEntity wolf = CreateWalkingWolf();

            RunTicks(WALK_TICKS);

            Assert.That(wolf.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(wolf.position.Value.x, Is.LessThan(SHORT_OF_THE_STEP_X));
        }

        [Test]
        public void LowCeilingAboveTheMob_KeepsItOffTheStep()
        {
            PlaceStep(1);
            int ceilingY = MovementTestWorld.FLAT_SURFACE_HEIGHT + 3;
            _world.PlaceBlocksInBox(new int3(-2, ceilingY, -2), new int3(STEP_X + 2, ceilingY, 2), BlockType.Stone);
            GameEntity wolf = CreateWalkingWolf();

            RunTicks(WALK_TICKS);

            Assert.That(wolf.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(wolf.position.Value.x, Is.LessThan(SHORT_OF_THE_STEP_X));
        }

        private GameEntity CreateWalkingWolf()
        {
            GameEntity wolf = _mobs.Create(_species, new MobSpawn(new GroundPositionFinder().At(0.5f, 0.5f), 0f));
            wolf.ReplaceDirection(_towardTheStep);

            return wolf;
        }

        private void PlaceStep(int heightInBlocks)
        {
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            int top = bottom + heightInBlocks - 1;
            _world.PlaceBlocksInBox(new int3(STEP_X, bottom, -2), new int3(STEP_X + PLATEAU_LENGTH, top, 2), BlockType.Stone);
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
