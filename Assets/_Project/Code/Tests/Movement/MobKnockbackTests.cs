using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Tests.Combat.Defaults;
using _Project.Code.Tests.Infrastructure;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class MobKnockbackTests
    {
        private const float KICK_SPEED = 8f;
        private const int TICKS_AFTER_KICK = 15;

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobSettings _mobSettings;
        private MobEntityFactory _mobs;
        private Systems _systems;
        private uint _tick = 100u;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly TestContentFinder _contentFinder = new TestContentFinder();
        public MobKnockbackTests()
        {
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

            Contexts contexts = _world.Contexts;
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(contexts, _catalog,
                    characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                    windupTrackingDependency: _testComposition.Get<WindupTracking>()
                ));
            _systems.Add(new ApplyMoveDirectionSystem(contexts, movementStepDependency: _testComposition.Get<MovementStep>()));
            _systems.Add(new ApplyGravitySystem(contexts, _world, _world.MovementSettings,
                    flightStepDependency: _testComposition.Get<FlightStep>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    swimStepDependency: _testComposition.Get<SwimStep>(),
                    waterDepthDependency: new WaterDepth()
                ));
            _systems.Add(new MoveWithVoxelCollisionSystem(contexts, _world, _world.MovementSettings,
                movementBodyReaderDependency: _testComposition.Get<MovementBodyReader>(),
                stepUpRulesDependency: _testComposition.Get<StepUpRules>(),
                swimStepDependency: _testComposition.Get<SwimStep>(),
                waterDepthDependency: new WaterDepth()
            ));
            _systems.Add(new MarkGroundedSystem(contexts, _world));
            _systems.Add(new DecayPendingImpulsesSystem(contexts, _world.MovementSettings, movementStepDependency: _testComposition.Get<MovementStep>()));
            _systems.Add(new ApplyKnockbackRequestsSystem(contexts, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()));
            _systems.Add(new CleanupCombatEffectRequestsSystem(contexts));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _world.Dispose();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void RunningMob_IsPushedSidewaysByAKick()
        {
            GameEntity wolf = CreateRunningWolf();
            float startX = wolf.position.Value.x;

            Kick(wolf, new float3(1f, 0f, 0f));
            RunTicks(TICKS_AFTER_KICK);

            Assert.That(wolf.position.Value.x - startX, Is.GreaterThan(0.5f), "Kick did not move the running werewolf");
        }

        [Test]
        public void Kick_FadesOnTheGround()
        {
            GameEntity wolf = CreateRunningWolf();

            Kick(wolf, new float3(1f, 0f, 0f));
            RunTicks(TICKS_AFTER_KICK * 4);
            float xBefore = wolf.position.Value.x;
            RunTicks(TICKS_AFTER_KICK);

            Assert.That(wolf.position.Value.x - xBefore, Is.LessThan(0.05f), "Push does not decay");
        }

        private GameEntity CreateRunningWolf()
        {
            MobSpeciesDefinition species = _contentFinder.FindSpecies(MobSpeciesIds.WOLF);
            GameEntity wolf = _mobs.Create(species, new MobSpawn(new GroundPositionFinder().At(0.5f, -20.5f), 0f));
            RunTicks(2);
            wolf.ReplaceDirection(new float3(0f, 0f, 1f));
            RunTicks(2);

            return wolf;
        }

        private void Kick(GameEntity target, float3 direction)
        {
            _world.Game.CreateEntity().AddKnockbackRequest(target.networkId.Value, 0u, direction, KICK_SPEED);
        }

        private void RunTicks(int ticks)
        {
            for (int index = 0; index < ticks; index++)
            {
                _tick++;

                if (_world.Game.hasSimulationTick)
                    _world.Game.ReplaceSimulationTick((int)_tick);
                else
                    _world.Game.SetSimulationTick((int)_tick);

                _systems.Execute();
                _systems.Cleanup();
            }
        }
    }
}
