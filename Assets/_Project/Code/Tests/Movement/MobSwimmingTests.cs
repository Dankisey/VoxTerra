using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class MobSwimmingTests
    {
        private const ushort WOLF_SPECIES_ID = 1;
        private const string WOLF_BITE_NAME = "WolfBite";
        private const int POOL_DEPTH_BLOCKS = 4;
        private const int POOL_HALF_WIDTH = 4;
        private const int POOL_FAR_X = 6;
        private const int POOL_NEAR_X = -6;
        private const int FLOAT_TICKS = 90;
        private const int EXIT_TICKS = 90;
        private const float TOLERANCE = 0.0001f;

        private readonly float3 _towardTheBank = new float3(1f, 0f, 0f);

        private MovementTestWorld _world;
        private SwimSettings _swim;
        private CombatCatalog _catalog;
        private MobSpeciesDefinition _species;
        private MobSettings _mobSettings;
        private MobEntityFactory _mobs;
        private Systems _systems;
        private uint _tick;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobSwimmingTests()
        {
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _swim = ScriptableObject.CreateInstance<SwimSettings>();
            _world.MovementSettings.ApplySwimForAuthoring(_swim);
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _species = _mobSpeciesDefinitionCreator.Create(WOLF_SPECIES_ID, FindBite(_catalog.Definitions));
            _mobSettings = ScriptableObject.CreateInstance<MobSettings>();
            _mobs = new MobEntityFactory(_world.Contexts, new NetworkIdAllocator(_world.Contexts), _catalog, _mobSettings);

            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_world.Contexts, _catalog,
                    characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                    windupTrackingDependency: _testComposition.Get<WindupTracking>()
                ));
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
            _systems.Add(new MarkSwimmingSystem(_world.Contexts, _world, _world.MovementSettings,
                    swimStepDependency: _testComposition.Get<SwimStep>(),
                    waterDepthDependency: new WaterDepth()
                ));
            _systems.Initialize();
            _tick = 100u;
            DigPool();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _world.Dispose();
            Object.DestroyImmediate(_mobSettings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_swim);
        }

        [Test]
        public void SwimmingSpecies_FloatsAtTheRestingDepth()
        {
            GameEntity wolf = CreateWolfAtPoolBottom();
            float restingFeet = WaterSurface() - _species.Height * _swim.FloatDepthShare;
            float highestFeet = wolf.position.Value.y;

            for (int index = 0; index < FLOAT_TICKS; index++)
            {
                RunTicks(1);
                highestFeet = math.max(highestFeet, wolf.position.Value.y);
            }

            Assert.That(wolf.isSwimming, Is.True);
            Assert.That(wolf.position.Value.y, Is.EqualTo(restingFeet).Within(TOLERANCE));
            Assert.That(highestFeet, Is.LessThanOrEqualTo(restingFeet + TOLERANCE));
        }

        [Test]
        public void SwimmingSpecies_SwimsAtTheStatShareOfItsSpeed()
        {
            GameEntity wolf = CreateWolfAtPoolBottom();
            RunTicks(FLOAT_TICKS);
            wolf.ReplaceDirection(_towardTheBank);
            RunTicks(1);
            float xBefore = wolf.position.Value.x;

            RunTicks(1);

            float swimSpeed = _species.MoveSpeed * wolf.swimSpeedShare.Value;
            Assert.That(wolf.swimSpeedShare.Value, Is.LessThan(1f), "Share comes from the catalog stat");
            Assert.That(wolf.position.Value.x - xBefore, Is.EqualTo(swimSpeed * SimulationTime.TICK_DELTA).Within(TOLERANCE));
        }

        [Test]
        public void SwimmingSpecies_StepsOutOntoAFlushBank()
        {
            GameEntity wolf = CreateWolfAtPoolBottom();
            RunTicks(FLOAT_TICKS);
            wolf.ReplaceDirection(_towardTheBank);

            RunTicks(EXIT_TICKS);

            Assert.That(wolf.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(wolf.position.Value.x, Is.GreaterThan(POOL_FAR_X + 1));
            Assert.That(wolf.isGrounded, Is.True);
            Assert.That(wolf.isSwimming, Is.False);
        }

        [Test]
        public void SpeciesThatCannotSwim_WalksAlongTheBottomAtFullSpeed()
        {
            _species.ApplyCanSwimForAuthoring(false);
            GameEntity wolf = CreateWolfAtPoolBottom();
            RunTicks(FLOAT_TICKS);
            wolf.ReplaceDirection(_towardTheBank);
            RunTicks(1);
            float xBefore = wolf.position.Value.x;

            RunTicks(1);

            Assert.That(wolf.isSwimming, Is.False);
            Assert.That(wolf.isGrounded, Is.True);
            Assert.That(wolf.position.Value.y, Is.EqualTo(PoolBottomFeet()).Within(TOLERANCE));
            Assert.That(wolf.position.Value.x - xBefore, Is.EqualTo(_species.MoveSpeed * SimulationTime.TICK_DELTA).Within(TOLERANCE));
        }

        private GameEntity CreateWolfAtPoolBottom()
        {
            return _mobs.Create(_species, new MobSpawn(new float3(0.5f, PoolBottomFeet(), 0.5f), 0f));
        }

        private void DigPool()
        {
            int top = MovementTestWorld.FLAT_SURFACE_HEIGHT;
            int bottom = top - POOL_DEPTH_BLOCKS + 1;
            _world.PlaceBlocksInBox(new int3(POOL_NEAR_X, bottom, -POOL_HALF_WIDTH), new int3(POOL_FAR_X, top, POOL_HALF_WIDTH), BlockType.Water);
        }

        private float PoolBottomFeet()
        {
            return MovementTestWorld.FLAT_SURFACE_HEIGHT - POOL_DEPTH_BLOCKS + 1;
        }

        private float WaterSurface()
        {
            return MovementTestWorld.GROUND_HEIGHT;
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
