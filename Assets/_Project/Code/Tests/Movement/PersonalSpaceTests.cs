using System.Collections.Generic;
using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.EntitasCore.Common;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class PersonalSpaceTests
    {
        private const float RADIUS = 0.45f;
        private const float HEIGHT = 1.25f;
        private const float SPACE_RADIUS = 0.8f;
        private const float START_GAP = 1f;
        private const float SEPARATION_SPEED = 1.5f;
        private const float TOLERANCE = 0.00001f;
        private const float CONTACT_TOLERANCE = 0.002f;
        private const float CENTER = 0.5f;
        private const int PACK_SIZE = 12;
        private const int PACK_COLUMNS = 4;
        private const int OBSERVATION_TICKS = 20;
        private const uint FIRST_ID = 100u;
        private const ushort SPECIES_ID = 11;
        private const float WALL_EDGE = 1f;
        private const int WALL_HEIGHT = 4;

        private MovementTestWorld _world;
        private SeparatePersonalSpacesSystem _spaces;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly MobBehaviourDefaults _mobBehaviourDefaults;
        private readonly MobSettingsValidator _mobSettingsValidator;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PersonalSpaceTests()
        {
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _mobBehaviourDefaults = _testComposition.Get<MobBehaviourDefaults>();
            _mobSettingsValidator = _testComposition.Get<MobSettingsValidator>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _spaces = new SeparatePersonalSpacesSystem(_world.Contexts, _world, _world.MovementSettings,
                bodySeparationDependency: _testComposition.Get<BodySeparation>(),
                movementStepDependency: _testComposition.Get<MovementStep>()
            );
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void ClosePair_GentlyReachesPersonalDistanceWithoutChangingPhysicalBodiesOrVelocity()
        {
            GameEntity left = CreateBody(_world, FIRST_ID, new float2(CENTER, CENTER), SPACE_RADIUS);
            GameEntity right = CreateBody(_world, FIRST_ID + 1u, new float2(CENTER + START_GAP, CENTER), SPACE_RADIUS);
            float3 velocity = new float3(2f, 0f, -1f);
            left.AddVelocity(velocity);
            right.AddVelocity(velocity);
            float3 leftStart = left.position.Value;
            float3 rightStart = right.position.Value;
            float maxStep = SEPARATION_SPEED * SimulationTime.TICK_DELTA;

            _spaces.Execute();

            Assert.That(left.position.Value.x, Is.LessThan(leftStart.x));
            Assert.That(right.position.Value.x, Is.GreaterThan(rightStart.x));
            Assert.That(math.distance(leftStart, left.position.Value), Is.LessThanOrEqualTo(maxStep + TOLERANCE));
            Assert.That(math.distance(rightStart, right.position.Value), Is.LessThanOrEqualTo(maxStep + TOLERANCE));

            for (int tick = 0; tick < OBSERVATION_TICKS; tick++)
                _spaces.Execute();

            Assert.That(math.distance(left.position.Value.xz, right.position.Value.xz), Is.EqualTo(SPACE_RADIUS * 2f).Within(CONTACT_TOLERANCE));
            Assert.That(left.position.Value.y, Is.EqualTo(leftStart.y));
            Assert.That(right.position.Value.y, Is.EqualTo(rightStart.y));
            Assert.That(left.velocity.Value, Is.EqualTo(velocity));
            Assert.That(right.velocity.Value, Is.EqualTo(velocity));
            Assert.That(left.capsuleShape.Radius, Is.EqualTo(RADIUS));
            Assert.That(right.capsuleShape.Height, Is.EqualTo(HEIGHT));
        }

        [Test]
        public void TwelveCloseBodies_SumOfAllCorrectionsOfEachTickStaysWithinTheSpeedBudget()
        {
            GameEntity[] pack = CreatePack(_world, false);
            float[] traveled = new float[PACK_SIZE];
            bool hasMoved = false;

            for (int index = 0; index < PACK_SIZE; index++)
            {
                int tracked = index;
                pack[index].OnComponentReplaced += (IEntity entity, int componentIndex, IComponent before, IComponent after) =>
                {
                    if (componentIndex != GameComponentsLookup.Position)
                        return;

                    float3 previous = ((PositionComponent)before).Value;
                    float3 current = ((PositionComponent)after).Value;
                    traveled[tracked] += math.distance(previous, current);
                };
            }

            float maxStep = SEPARATION_SPEED * SimulationTime.TICK_DELTA;

            for (int tick = 0; tick < OBSERVATION_TICKS; tick++)
            {
                for (int index = 0; index < PACK_SIZE; index++)
                    traveled[index] = 0f;

                _spaces.Execute();

                for (int index = 0; index < PACK_SIZE; index++)
                {
                    Assert.That(traveled[index], Is.LessThanOrEqualTo(maxStep + TOLERANCE), "tick " + tick + ", body " + pack[index].networkId.Value);
                    hasMoved |= traveled[index] > TOLERANCE;
                    AssertOutsideBlocks(pack[index]);
                }

                AssertPhysicalSeparation(pack);
            }

            Assert.That(hasMoved, Is.True, "Budget was checked on a moving dense group");
        }

        [Test]
        public void ThirdBodyWithoutPersonalSpace_BlocksASoftCorrectionButIsNotPushed()
        {
            GameEntity left = CreateBody(_world, FIRST_ID, new float2(CENTER, CENTER), SPACE_RADIUS);
            GameEntity right = CreateBody(_world, FIRST_ID + 1u, new float2(CENTER + START_GAP, CENTER), SPACE_RADIUS);
            GameEntity blocker = CreateBody(_world, FIRST_ID + 2u, new float2(CENTER - RADIUS * 2f, CENTER), 0f);
            float3 leftStart = left.position.Value;
            float3 blockerStart = blocker.position.Value;
            float3 rightStart = right.position.Value;

            _spaces.Execute();

            Assert.That(left.position.Value, Is.EqualTo(leftStart), "Cannot retreat into the player behind");
            Assert.That(blocker.position.Value, Is.EqualTo(blockerStart), "Bodies without personal space receive no soft push");
            Assert.That(right.position.Value.x, Is.GreaterThan(rightStart.x), "A free member can still move away");
            AssertPhysicalSeparation(new[] { left, right, blocker });
        }

        [Test]
        public void BodyPinnedToWall_LeavesTheOtherItsBudgetWithoutEnteringBlocks()
        {
            int ground = (int)MovementTestWorld.GROUND_HEIGHT;
            _world.PlaceBlocksInBox(new int3(0, ground, -2), new int3(0, ground + WALL_HEIGHT, 2), BlockType.Stone);
            GameEntity left = CreateBody(_world, FIRST_ID, new float2(WALL_EDGE + RADIUS, CENTER), SPACE_RADIUS);
            GameEntity right = CreateBody(_world, FIRST_ID + 1u, new float2(WALL_EDGE + RADIUS + START_GAP, CENTER), SPACE_RADIUS);
            float3 rightStart = right.position.Value;
            float maxStep = SEPARATION_SPEED * SimulationTime.TICK_DELTA;

            _spaces.Execute();

            Assert.That(left.position.Value.x, Is.EqualTo(WALL_EDGE + RADIUS).Within(TOLERANCE));
            Assert.That(right.position.Value.x, Is.GreaterThan(rightStart.x));
            Assert.That(math.distance(rightStart, right.position.Value), Is.LessThanOrEqualTo(maxStep + TOLERANCE));
            AssertOutsideBlocks(left);
            AssertOutsideBlocks(right);
        }

        [Test]
        public void ReversedCreation_WithTheSameNetworkIdsProducesTheSamePositionBits()
        {
            using (MovementTestWorld reversedWorld = new MovementTestWorld())
            {
                GameEntity[] forward = CreatePack(_world, false);
                GameEntity[] reversed = CreatePack(reversedWorld, true);
                SeparatePersonalSpacesSystem reversedSpaces = new SeparatePersonalSpacesSystem(reversedWorld.Contexts, reversedWorld, reversedWorld.MovementSettings,
                    bodySeparationDependency: _testComposition.Get<BodySeparation>(),
                    movementStepDependency: _testComposition.Get<MovementStep>()
                );

                for (int tick = 0; tick < OBSERVATION_TICKS; tick++)
                {
                    _spaces.Execute();
                    reversedSpaces.Execute();
                }

                for (int index = 0; index < PACK_SIZE; index++)
                    Assert.That(math.asuint(reversed[index].position.Value), Is.EqualTo(math.asuint(forward[index].position.Value)));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MissingOrZeroPersonalSpace_DoesNotParticipateInSoftSeparation(bool hasZeroSpace)
        {
            GameEntity left = CreateBody(_world, FIRST_ID, new float2(CENTER, CENTER), SPACE_RADIUS);
            GameEntity right = CreateBody(_world, FIRST_ID + 1u, new float2(CENTER + START_GAP, CENTER), 0f);

            if (hasZeroSpace)
                right.AddPersonalSpace(0f);

            float3 leftStart = left.position.Value;
            float3 rightStart = right.position.Value;

            _spaces.Execute();

            Assert.That(left.position.Value, Is.EqualTo(leftStart));
            Assert.That(right.position.Value, Is.EqualTo(rightStart));
        }

        [Test]
        public void BodiesOnDifferentFloors_DoNotSeparateByPersonalSpace()
        {
            GameEntity left = CreateBody(_world, FIRST_ID, new float2(CENTER, CENTER), SPACE_RADIUS);
            GameEntity above = CreateBody(_world, FIRST_ID + 1u, new float2(CENTER + START_GAP, CENTER), SPACE_RADIUS);
            above.ReplacePosition(above.position.Value + new float3(0f, HEIGHT, 0f));
            float3 leftStart = left.position.Value;
            float3 upperStart = above.position.Value;

            _spaces.Execute();

            Assert.That(left.position.Value, Is.EqualTo(leftStart));
            Assert.That(above.position.Value, Is.EqualTo(upperStart));
        }

        [Test]
        public void WorldTick_UsesPersonalSpaceAfterPhysicalSeparation()
        {
            GameEntity left = _world.CreateCharacter(new GroundPositionFinder().At(CENTER, CENTER), 0f, 0f, true);
            GameEntity right = _world.CreateCharacter(new GroundPositionFinder().At(CENTER + START_GAP, CENTER), 0f, 0f, true);
            left.AddPersonalSpace(SPACE_RADIUS);
            right.AddPersonalSpace(SPACE_RADIUS);

            _world.RunTicks(1);

            Assert.That(math.distance(left.position.Value.xz, right.position.Value.xz), Is.GreaterThan(START_GAP));
            Assert.That(left.capsuleShape.Radius, Is.EqualTo(MovementTestWorld.CHARACTER_RADIUS));
        }

        [TestCase(SPACE_RADIUS)]
        [TestCase(0f)]
        public void MobFactory_CopiesPersonalSpaceWithoutIncreasingTheCapsule(float spaceRadius)
        {
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            MobSpeciesDefinition species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, null);
            MobSettings mobSettings = ScriptableObject.CreateInstance<MobSettings>();

            try
            {
                catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
                species.ApplyPersonalSpaceForAuthoring(spaceRadius);
                MobEntityFactory factory = new MobEntityFactory(_world.Contexts, new NetworkIdAllocator(_world.Contexts), catalog, mobSettings);
                GameEntity mob = factory.Create(species, new MobSpawn(new GroundPositionFinder().At(CENTER, CENTER), 0f));

                Assert.That(mob.hasPersonalSpace, Is.EqualTo(spaceRadius > 0f));

                if (spaceRadius > 0f)
                    Assert.That(mob.personalSpace.Value, Is.EqualTo(spaceRadius));

                Assert.That(mob.capsuleShape.Radius, Is.EqualTo(species.Radius));
            }
            finally
            {
                Object.DestroyImmediate(mobSettings);
                Object.DestroyImmediate(species);
                Object.DestroyImmediate(catalog);
            }
        }

        [TestCase(SPACE_RADIUS, true)]
        [TestCase(0f, true)]
        [TestCase(-1f, false)]
        [TestCase(float.NaN, false)]
        [TestCase(float.PositiveInfinity, false)]
        [TestCase(float.NegativeInfinity, false)]
        public void PersonalSpaceRadius_MustBeFiniteAndNonnegative(float radius, bool expectsValid)
        {
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            MobSettings settings = ScriptableObject.CreateInstance<MobSettings>();
            MobPathSettings paths = ScriptableObject.CreateInstance<MobPathSettings>();
            MobSpeciesDefinition species = null;
            MobBehaviourDefinition behaviour = null;

            try
            {
                catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
                CombatActionDefinition attack = catalog.Definitions.ActionById((ushort)CombatActionId.CreatureAttack);
                species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, attack);
                behaviour = _mobBehaviourDefaults.CreateWolf(_mobBehaviourDefaults.FindReturnHomeShield(catalog.Definitions));
                species.ApplyPathSettingsForAuthoring(paths);
                species.ApplyBehaviourForAuthoring(behaviour);
                species.ApplyPersonalSpaceForAuthoring(radius);
                settings.AddSpeciesForAuthoring(species);
                List<string> errors = new List<string>();

                bool isValid = _mobSettingsValidator.TryValidate(settings, catalog.Definitions, errors);

                Assert.That(isValid, Is.EqualTo(expectsValid), string.Join("\n", errors));

                if (expectsValid == false)
                    Assert.That(errors, Has.Some.Contains("personal space radius"));
            }
            finally
            {
                Object.DestroyImmediate(species);
                Object.DestroyImmediate(behaviour);
                Object.DestroyImmediate(paths);
                Object.DestroyImmediate(settings);
                Object.DestroyImmediate(catalog);
            }
        }

        private GameEntity[] CreatePack(MovementTestWorld world, bool isReversed)
        {
            GameEntity[] pack = new GameEntity[PACK_SIZE];

            for (int order = 0; order < PACK_SIZE; order++)
            {
                int index = isReversed ? PACK_SIZE - order - 1 : order;
                float2 feet = new float2(CENTER + (index % PACK_COLUMNS) * START_GAP, CENTER + (index / PACK_COLUMNS) * START_GAP);
                pack[index] = CreateBody(world, FIRST_ID + (uint)index, feet, SPACE_RADIUS);
            }

            return pack;
        }

        private GameEntity CreateBody(MovementTestWorld world, uint networkId, float2 feet, float spaceRadius)
        {
            GameEntity entity = world.Game.CreateEntity();
            entity.AddNetworkId(networkId);
            entity.AddPosition(new GroundPositionFinder().At(feet.x, feet.y));
            entity.AddCapsuleShape(RADIUS, HEIGHT);
            entity.isAlive = true;

            if (spaceRadius > 0f)
                entity.AddPersonalSpace(spaceRadius);

            return entity;
        }

        private void AssertPhysicalSeparation(GameEntity[] bodies)
        {
            for (int left = 0; left < bodies.Length - 1; left++)
            {
                for (int right = left + 1; right < bodies.Length; right++)
                {
                    float distance = math.distance(bodies[left].position.Value.xz, bodies[right].position.Value.xz);
                    float minDistance = bodies[left].capsuleShape.Radius + bodies[right].capsuleShape.Radius;
                    Assert.That(distance, Is.GreaterThanOrEqualTo(minDistance - CONTACT_TOLERANCE));
                }
            }
        }

        private void AssertOutsideBlocks(GameEntity body)
        {
            bool isBlocked = default(VoxelBox).IsBlocked(_world, body.position.Value, body.capsuleShape.Radius, body.capsuleShape.Height, out _, out _);

            Assert.That(isBlocked, Is.False);
        }
    }
}
