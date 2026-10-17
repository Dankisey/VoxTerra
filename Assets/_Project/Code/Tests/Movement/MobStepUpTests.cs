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

        private static readonly float3 TowardTheStep = new float3(1f, 0f, 0f);

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobSpeciesDefinition _species;
        private MobSettings _mobSettings;
        private MobEntityFactory _mobs;
        private Systems _systems;
        private uint _tick;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateBaseline());
            _species = MobSpeciesDefinition.Create(WOLF_SPECIES_ID, FindBite(_catalog.Definitions));
            _mobSettings = ScriptableObject.CreateInstance<MobSettings>();
            _mobs = new MobEntityFactory(_world.Contexts, new NetworkIdAllocator(_world.Contexts), _catalog, _mobSettings);

            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_world.Contexts, _catalog);
            _systems = new Systems();
            _systems.Add(capabilities);
            _systems.Add(new AdvanceMobActionsSystem(_world.Contexts, _catalog, _mobSettings));
            _systems.Add(capabilities);
            _systems.Add(new ApplyMoveDirectionSystem(_world.Contexts));
            _systems.Add(new ApplyGravitySystem(_world.Contexts, _world, _world.MovementSettings));
            _systems.Add(new MoveWithVoxelCollisionSystem(_world.Contexts, _world, _world.MovementSettings));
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
            Assert.That(largestRise, Is.LessThanOrEqualTo(riseLimit + TOLERANCE), "подъём не должен быть телепортом");
            Assert.That(highestFeet, Is.LessThanOrEqualTo(MovementTestWorld.GROUND_HEIGHT + 1f + TOLERANCE), "подскока над ступенью нет");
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
            GameEntity wolf = _mobs.Create(_species, MobSpawn.At(MovementTestWorld.GroundPosition(0.5f, 0.5f), 0f));
            wolf.ReplaceDirection(TowardTheStep);

            return wolf;
        }

        /// <summary>Поперечная стена на <see cref="STEP_X"/> заданной высоты над полом.</summary>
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

        private static CombatActionDefinition FindBite(CombatCatalogData definitions)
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
