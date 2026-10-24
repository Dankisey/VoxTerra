using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatTargetingBehaviourTests
    {
        private const uint SERVER_TICK = 100u;
        private const uint PAST_TICK = 99u;
        private const uint SOURCE_ID = 1u;
        private const uint TARGET_ID = 2u;
        private const uint HIGHER_ID = 3u;
        private const uint NEAREST_ID = 4u;
        private const ushort ACTION_ID = 501;
        private const byte SOURCE_TEAM = 1;
        private const byte ENEMY_TEAM = 2;
        private const float BODY_RADIUS = 0.4f;
        private const float BODY_HEIGHT = 2f;
        private const float FULL_HEALTH = 100f;
        private const float REACH = 6f;
        private const float EPSILON = 0.0001f;
        private const float QUARTER_TURN = math.PI * 0.5f;
        private const float FULL_POTENCY = 1f;
        private const float HALF_HEIGHT = BODY_HEIGHT * 0.5f;
        private const int WALL_Z = 2;
        private const int ONE_NEIGHBOUR = 1;
        private const int TWO_NEIGHBOURS = 2;
        private const int THREE_NEIGHBOURS = 3;
        private const int AT_ACTIVE_START = 0;
        private const byte BODY_ZONE = 0;

        private readonly List<GameEntity> _candidates = new List<GameEntity>();
        private readonly List<CombatActionDefinition> _definitions = new List<CombatActionDefinition>();
        private Contexts _contexts;
        private CombatCatalog _catalog;
        private CombatHistory _history;
        private TestWorld _world;
        private ActionTargetResolver _resolver;
        private GameEntity _source;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatTargetingBehaviourTests()
        {
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _combatPoseReader = _testComposition.Get<CombatPoseReader>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick((int)SERVER_TICK);
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _history = new CombatHistory();
            _world = new TestWorld();
            _resolver = new ActionTargetResolver(_contexts.game, _world, _catalog, _history,
                aimedTargetRulesDependency: _testComposition.Get<AimedTargetRules>(),
                combatAimOriginDependency: _testComposition.Get<CombatAimOrigin>(),
                combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                combatPoseGeometryDependency: _testComposition.Get<CombatPoseGeometry>(),
                combatPoseReaderDependency: _combatPoseReader,
                combatTargetingModulesDependency: _testComposition.Get<CombatTargetingModules>(),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                lookDirectionDependency: _testComposition.Get<LookDirection>(),
                teamRelationDependency: _testComposition.Get<TeamRelation>(),
                voxelRaycastDependency: _testComposition.Get<VoxelRaycast>(),
                abilityAimCalculatorDependency: new AbilityAimCalculator(
                    claimedAimPoint: _testComposition.Get<ClaimedAimPoint>(),
                    modules: _testComposition.Get<CombatTargetingModules>(),
                    lookDirection: _testComposition.Get<LookDirection>(),
                    aimOrigin: _testComposition.Get<CombatAimOrigin>()
                )
            );
            _source = CreateCharacter(SOURCE_ID, float3.zero, SOURCE_TEAM);
            _source.AddCombatActionState(default);
            _source.AddInput(new InputCommand { Tick = SERVER_TICK });
        }

        [TearDown]
        public void TearDown()
        {
            _contexts.game.DestroyAllEntities();
            _candidates.Clear();

            foreach (CombatActionDefinition definition in _definitions)
                Object.DestroyImmediate(definition);

            _definitions.Clear();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void Self_SelectsOnlyTheCasterAndKeepsItsFeetAndLockedDirection()
        {
            CreateCharacter(TARGET_ID, new float3(0f, 0f, 1f), ENEMY_TEAM);
            _source.ReplaceCombatActionState(new CombatActionState { LockedYaw = QUARTER_TURN });

            AbilityTargetBuffer result = Resolve(new SelfCombatTargetingData());

            AssertIds(result, SOURCE_ID);
            AssertVector(result.Point, float3.zero);
            AssertVector(result.Direction, new float3(1f, 0f, 0f));
        }

        [Test]
        public void PackMembers_SelectsLivingOthersAcrossDistanceAndWalls_InNetworkIdOrder()
        {
            const uint PACK_ID = 7u;
            const uint OTHER_PACK_ID = 8u;
            _source.AddMobPackId(PACK_ID);
            GameEntity farther = CreateCharacter(HIGHER_ID, new float3(0f, 0f, 80f), SOURCE_TEAM);
            farther.AddMobPackId(PACK_ID);
            GameEntity closer = CreateCharacter(TARGET_ID, new float3(0f, 0f, 10f), SOURCE_TEAM);
            closer.AddMobPackId(PACK_ID);
            GameEntity outsider = CreateCharacter(NEAREST_ID, new float3(0f, 0f, 1f), SOURCE_TEAM);
            outsider.AddMobPackId(OTHER_PACK_ID);
            GameEntity dead = CreateCharacter(5u, new float3(0f, 0f, 1f), SOURCE_TEAM);
            dead.AddMobPackId(PACK_ID);
            dead.isDead = true;
            _world.HasWall = true;

            AbilityTargetBuffer first = Resolve(new PackMembersCombatTargetingData());
            _candidates.Reverse();
            AbilityTargetBuffer reversed = Resolve(new PackMembersCombatTargetingData());

            AssertIds(first, TARGET_ID, HIGHER_ID);
            AssertIds(reversed, TARGET_ID, HIGHER_ID);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PackMembers_WithoutAPackNeverBuffsOtherUnassignedCreatures(bool hasZeroPack)
        {
            if (hasZeroPack)
                _source.AddMobPackId(0u);

            CreateCharacter(TARGET_ID, float3.zero, SOURCE_TEAM).AddMobPackId(0u);

            AssertIds(Resolve(new PackMembersCombatTargetingData()));
        }

        [TestCase(AimKind.Direction, false)]
        [TestCase(AimKind.Direction, true)]
        [TestCase(AimKind.AimPoint, false)]
        [TestCase(AimKind.AimPoint, true)]
        [TestCase(AimKind.PointFromAim, false)]
        [TestCase(AimKind.PointFromAim, true)]
        public void Aim_UsesTheCurrentLookAndStopsAtTheWorldOrCasterReach(AimKind kind, bool hasWall)
        {
            _world.HasWall = hasWall;
            _source.ReplaceCombatActionState(new CombatActionState { LockedYaw = QUARTER_TURN });

            AbilityTargetBuffer result = Resolve(AimTargeting(kind));

            AssertIds(result);
            Assert.That(result.Point.x, Is.EqualTo(0f).Within(EPSILON));
            Assert.That(result.Point.z, Is.GreaterThan(0f));
            Assert.That(math.length(result.Direction), Is.EqualTo(1f).Within(EPSILON));
            AssertVector(result.Direction, result.Point / math.length(result.Point));

            if (hasWall)
                AssertVector(result.Point, new float3(0f, _catalog.Aim.PivotOffset.y, WALL_Z));
            else
                Assert.That(math.length(result.Point), Is.EqualTo(REACH).Within(EPSILON));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Area_FiltersSidesAndAddsSelfBeforeTheNeighbourLimit(bool isVolume)
        {
            CreateCharacter(TARGET_ID, new float3(0f, 0f, 1f), SOURCE_TEAM);
            CreateCharacter(HIGHER_ID, new float3(0f, 0f, 2f), ENEMY_TEAM);
            CreateCharacter(NEAREST_ID, new float3(0f, 0f, 3f), SOURCE_TEAM);

            AbilityTargetBuffer allies = Resolve(Area(isVolume, CombatTargetSide.Allies, true, ONE_NEIGHBOUR));
            AbilityTargetBuffer enemies = Resolve(Area(isVolume, CombatTargetSide.Enemies, false, ONE_NEIGHBOUR));
            AbilityTargetBuffer everyone = Resolve(Area(isVolume, CombatTargetSide.Everyone, false, THREE_NEIGHBOURS));

            AssertIds(allies, SOURCE_ID, TARGET_ID);
            AssertIds(enemies, HIGHER_ID);
            AssertIds(everyone, TARGET_ID, HIGHER_ID, NEAREST_ID);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Area_PicksNearestThenNetworkIdDespiteCreationAndCandidateOrder(bool isVolume)
        {
            CreateCharacter(HIGHER_ID, new float3(1f, 0f, 2f), ENEMY_TEAM);
            CreateCharacter(TARGET_ID, new float3(-1f, 0f, 2f), ENEMY_TEAM);
            CreateCharacter(NEAREST_ID, new float3(0f, 0f, 1f), ENEMY_TEAM);
            CombatTargetingData targeting = Area(isVolume, CombatTargetSide.Enemies, false, TWO_NEIGHBOURS);

            AbilityTargetBuffer firstOrder = Resolve(targeting);
            _candidates.Reverse();
            AbilityTargetBuffer reversedOrder = Resolve(targeting);

            AssertIds(firstOrder, NEAREST_ID, TARGET_ID);
            AssertIds(reversedOrder, NEAREST_ID, TARGET_ID);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Area_RepeatedResolutionAllocatesNoManagedMemoryAfterWarmup(bool isVolume)
        {
            const int WARMUP_CALLS = 64;
            const int MEASURED_CALLS = 256;
            const int EXPECTED_TARGETS_PER_CALL = 2;
            CreateCharacter(HIGHER_ID, new float3(1f, 0f, 2f), ENEMY_TEAM);
            CreateCharacter(TARGET_ID, new float3(-1f, 0f, 2f), ENEMY_TEAM);
            ActionInstructionData instruction = new ActionInstructionData(
                new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, AT_ACTIVE_START),
                Area(isVolume),
                new HealCombatEffectData(FULL_POTENCY)
            );
            CombatActionDefinition definition = _combatActionDefinitionCreator.Create(ACTION_ID, instruction);
            _definitions.Add(definition);
            ActionFiring firing = new ActionFiring(_source, definition, 0, SERVER_TICK, actionTriggerClockDependency: _testComposition.Get<ActionTriggerClock>());

            for (int call = 0; call < WARMUP_CALLS; call++)
                _resolver.Resolve(firing, _candidates);

            int totalTargets = 0;
            long before = GC.GetAllocatedBytesForCurrentThread();

            for (int call = 0; call < MEASURED_CALLS; call++)
            {
                AbilityTargetBuffer result = _resolver.Resolve(firing, _candidates);
                totalTargets += result.Count;
            }

            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.That(totalTargets, Is.EqualTo(MEASURED_CALLS * EXPECTED_TARGETS_PER_CALL));
            Assert.That(allocated, Is.Zero, "Repeated targeting resolution must reuse its services and buffers.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Area_RewindsTargetsButUsesThePresentCasterPosition(bool isVolume)
        {
            GameEntity target = CreateCharacter(TARGET_ID, new float3(0f, 0f, 2f), ENEMY_TEAM);
            Record(PAST_TICK, target);
            _history.Record(_combatPoseReader.ReadBodyAt(_source, new float3(0f, 0f, 20f)));
            target.ReplacePosition(new float3(0f, 0f, 20f));
            CombatTargetingData targeting = Area(isVolume);

            AbilityTargetBuffer historical = Resolve(targeting, PAST_TICK);
            AbilityTargetBuffer present = Resolve(targeting, SERVER_TICK);

            AssertIds(historical, TARGET_ID);
            AssertIds(present);
            AssertVector(historical.Point, _source.position.Value);
        }

        [TestCase(99u, false)]
        [TestCase(1u, true)]
        [TestCase(101u, true)]
        public void Area_MissingOldOrFutureHistoryNeverFallsBackToThePresentBody(uint tick, bool hasFrame)
        {
            GameEntity target = CreateCharacter(TARGET_ID, new float3(0f, 0f, 2f), ENEMY_TEAM);

            if (hasFrame)
                Record(tick, target);

            AbilityTargetBuffer result = Resolve(Area(false), tick);

            AssertIds(result);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Area_AWorldWallHidesATargetInsideItsVolume(bool isVolume)
        {
            _world.HasWall = true;
            CreateCharacter(TARGET_ID, new float3(0f, 0f, 4f), ENEMY_TEAM);

            AbilityTargetBuffer result = Resolve(Area(isVolume));

            AssertIds(result);
        }

        [TestCase(AimedScenario.Visible)]
        [TestCase(AimedScenario.NoClaim)]
        [TestCase(AimedScenario.Wall)]
        [TestCase(AimedScenario.MissingHistory)]
        public void AimedTarget_RequiresAClaimAVisibleBodyAndTheRequestedHistory(AimedScenario scenario)
        {
            GameEntity target = CreateCharacter(TARGET_ID, new float3(0f, 0f, 4f), ENEMY_TEAM);

            if (scenario != AimedScenario.NoClaim)
                _source.AddCombatActionTarget(TARGET_ID);

            if (scenario != AimedScenario.MissingHistory)
                Record(PAST_TICK, target);

            target.ReplacePosition(new float3(0f, 0f, 20f));
            _world.HasWall = scenario == AimedScenario.Wall;

            AbilityTargetBuffer result = Resolve(new AimedTargetCombatTargetingData(REACH), PAST_TICK);

            if (scenario == AimedScenario.Visible)
            {
                AssertIds(result, TARGET_ID);
                AssertVector(result.Point, new float3(0f, HALF_HEIGHT, 4f));
            }
            else
            {
                AssertIds(result);
                AssertVector(result.Point, _source.position.Value);
            }
        }

        [TestCase(TrackedScenario.Ready)]
        [TestCase(TrackedScenario.NoAim)]
        [TestCase(TrackedScenario.DeadTarget)]
        public void TrackedProjectile_UsesTheStoredMobAimOnlyWhileItsTargetIsLiving(TrackedScenario scenario)
        {
            const float AIM_HEIGHT = 1.3f;
            const float AIM_DISTANCE = 5f;
            float3 aim = new float3(0f, AIM_HEIGHT, AIM_DISTANCE);
            GameEntity target = CreateCharacter(TARGET_ID, new float3(3f, 0f, 4f), ENEMY_TEAM);
            _source.AddCombatActionTarget(TARGET_ID);

            if (scenario != TrackedScenario.NoAim)
                _source.AddMobAimPoint(aim, TARGET_ID);

            target.isDead = scenario == TrackedScenario.DeadTarget;

            AbilityTargetBuffer result = Resolve(new TrackedProjectileCombatTargetingData());

            AssertIds(result);

            if (scenario == TrackedScenario.Ready)
            {
                AssertVector(result.Point, aim);
                AssertVector(result.Direction, new float3(0f, 0f, 1f));
            }
            else
            {
                AssertVector(result.Point, _source.position.Value);
                AssertVector(result.Direction, float3.zero);
            }
        }

        private AbilityTargetBuffer Resolve(CombatTargetingData targeting, uint tick = SERVER_TICK)
        {
            ActionInstructionData instruction = new ActionInstructionData(
                new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, AT_ACTIVE_START),
                targeting,
                new HealCombatEffectData(FULL_POTENCY)
            );
            CombatActionDefinition definition = _combatActionDefinitionCreator.Create(ACTION_ID, instruction);
            _definitions.Add(definition);
            ActionFiring firing = new ActionFiring(_source, definition, 0, tick, actionTriggerClockDependency: _testComposition.Get<ActionTriggerClock>());

            return _resolver.Resolve(firing, _candidates);
        }

        private GameEntity CreateCharacter(uint networkId, float3 position, byte team)
        {
            GameEntity entity = _contexts.game.CreateEntity();
            entity.AddNetworkId(networkId);
            entity.AddPosition(position);
            entity.AddRotation(quaternion.identity);
            entity.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            entity.AddHealth(FULL_HEALTH, FULL_HEALTH);
            entity.AddTeamId(team);
            entity.isPlayer = true;
            _candidates.Add(entity);

            return entity;
        }

        private CombatTargetingData AimTargeting(AimKind kind)
        {
            return kind switch
            {
                AimKind.Direction => new DirectionCombatTargetingData(REACH),
                AimKind.AimPoint => new AimPointCombatTargetingData(REACH),
                _ => new PointFromAimCombatTargetingData(REACH)
            };
        }

        private CombatTargetingData Area(
            bool isVolume,
            CombatTargetSide side = CombatTargetSide.Enemies,
            bool includesSelf = false,
            int maxTargets = CombatRuntimeLimits.TARGET_CAPACITY
        )
        {
            if (isVolume == false)
                return new RadialAroundSelfCombatTargetingData(REACH, maxTargets, side, includesSelf);

            CombatHitShapeDefinition sphere = new CombatHitShapeDefinition(
                CombatHitShapeType.Sphere,
                new Vector3(0f, HALF_HEIGHT, 0f),
                REACH,
                BODY_HEIGHT,
                0f,
                BODY_ZONE,
                FULL_POTENCY
            );

            return new TargetsInVolumeCombatTargetingData(sphere, maxTargets, side, includesSelf);
        }

        private void Record(uint tick, GameEntity target)
        {
            _history.BeginTick(tick);
            _history.Record(_combatPoseReader.ReadBodyAt(target, target.position.Value));
        }

        private void AssertIds(AbilityTargetBuffer result, params uint[] expected)
        {
            uint[] actual = new uint[result.Count];

            for (int index = 0; index < result.Count; index++)
                actual[index] = result.NetworkIdAt(index);

            Assert.That(actual, Is.EqualTo(expected));
        }

        private void AssertVector(float3 actual, float3 expected)
        {
            Assert.That(math.distance(actual, expected), Is.LessThan(EPSILON), actual + " != " + expected);
        }

        public enum AimKind
        {
            Direction,
            AimPoint,
            PointFromAim
        }

        public enum AimedScenario
        {
            Visible,
            NoClaim,
            Wall,
            MissingHistory
        }

        public enum TrackedScenario
        {
            Ready,
            NoAim,
            DeadTarget
        }

        private sealed class TestWorld : IWorld
        {
            public bool HasWall;

            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return HasWall && worldPosition.z == WALL_Z;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
