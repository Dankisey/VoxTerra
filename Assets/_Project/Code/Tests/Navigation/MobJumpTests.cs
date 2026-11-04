using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Tests.Movement;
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

namespace _Project.Code.Tests.Navigation
{
    [TestFixture]
    public sealed class MobJumpTests
    {
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int SURFACE = MovementTestWorld.FLAT_SURFACE_HEIGHT;
        private const int TAKEOFF_X = 2;
        private const int TRENCH_DEPTH = 5;
        private const int FLIGHT_TICKS = 45;
        private const float TOLERANCE = 0.0001f;
        private const uint FIRST_TICK = 100u;

        private readonly float3 _towardTheGap = new float3(1f, 0f, 0f);

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobSettings _mobSettings;
        private MobEntityFactory _mobs;
        private Systems _systems;
        private uint _tick;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly StrikeVolumeFinder _strikeVolumeFinder;
        private readonly ActionEventRecorder _actionEventRecorder = new ActionEventRecorder(actionEventRulesDependency: new ActionEventRules());
        private readonly ActionEventRules _actionEventRules = new ActionEventRules();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly TestContentFinder _contentFinder = new TestContentFinder();
        public MobJumpTests()
        {
            _bodyHitboxFinder = _testComposition.Get<BodyHitboxFinder>();
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
            _strikeVolumeFinder = _testComposition.Get<StrikeVolumeFinder>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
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
            _systems.Add(new ApplyJumpSystem(_world.Contexts, movementStepDependency: _testComposition.Get<MovementStep>()));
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
            _tick = FIRST_TICK;
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _world.Dispose();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void WolfAsset_CanJumpAndItsPathAllowsJumps()
        {
            MobSpeciesDefinition wolf = LoadWolf();

            Assert.That(wolf.CanJump, Is.True);
            Assert.That(wolf.ToPathAgent().CanJump, Is.True, "Werewolf path must include the jump");
        }

        [Test]
        public void WolfAsset_ClearsTheLongestGapItsPathAllows()
        {
            MobSpeciesDefinition wolf = LoadWolf();
            int jumpBlocks = wolf.ToPathAgent().JumpBlocks;
            int landingX = TAKEOFF_X + jumpBlocks;
            _world.PlaceBlocksInBox(
                new int3(TAKEOFF_X + 1, SURFACE - TRENCH_DEPTH + 1, -8),
                new int3(landingX - 1, SURFACE, 8),
                BlockType.Air
            );

            GameEntity mob = _mobs.Create(wolf, new MobSpawn(new float3(TAKEOFF_X + 0.5f, GROUND, 0.5f), 0f));
            RunTicks(2);
            Assert.That(mob.isGrounded, Is.True);

            mob.ReplaceDirection(_towardTheGap);
            mob.isJumpSelfRequest = true;
            RunTicks(FLIGHT_TICKS);

            Assert.That(mob.position.Value.y, Is.EqualTo(GROUND).Within(TOLERANCE), "Werewolf reached the edge without falling into the ditch");
            Assert.That(mob.position.Value.x, Is.GreaterThan(landingX), "Landed across the gap");
        }

        private void RunTicks(int ticks)
        {
            for (int index = 0; index < ticks; index++)
            {
                _tick++;
                _world.Game.ReplaceSimulationTick((int)_tick);
                _systems.Execute();
                _systems.Cleanup();
            }
        }

        private MobSpeciesDefinition LoadWolf()
        {
            MobSpeciesDefinition wolf = _contentFinder.FindSpecies(MobSpeciesIds.WOLF);
            Assert.That(wolf.PathSettings, Is.Not.Null, "Werewolf has no path settings");

            return wolf;
        }
    }
}
