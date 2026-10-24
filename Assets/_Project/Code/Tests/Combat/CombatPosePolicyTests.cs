using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatPosePolicyTests
    {
        private const uint SOURCE_ID = 1u;
        private const uint TARGET_ID = 2u;
        private const uint JUDGED_TICK = 20u;
        private const uint SERVER_TICK = JUDGED_TICK + 2u;
        private const uint ACTION_INSTANCE_ID = 3u;
        private const ushort REQUEST_ID = 4;
        private const float BODY_RADIUS = 0.4f;
        private const float BODY_HEIGHT = 1.6f;
        private const float FULL_HEALTH = 100f;
        private const float ATTACK_RADIUS = 2f;
        private const float AIM_REACH = 2f;
        private const float PROJECTILE_RADIUS = 0.05f;
        private const byte BODY_ZONE = 0;
        private const float FULL_DAMAGE = 1f;
        private const int ONE_TARGET = 1;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private GameEntity _source;
        private GameEntity _target;
        private CombatActionDefinition _strike;
        private int _strikeInstructionIndex;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly AimedTargetRules _aimedTargetRules;
        private readonly CombatActionSource _combatActionSource;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatCatalogTestFactory _combatCatalogTestFactory;
        private readonly CombatEffectEmitter _combatEffectEmitter;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly TeamRelation _teamRelation;
        private readonly VoxelRaycast _voxelRaycast;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatPosePolicyTests()
        {
            _actionTriggerClock = _testComposition.Get<ActionTriggerClock>();
            _aimedTargetRules = _testComposition.Get<AimedTargetRules>();
            _combatActionSource = _testComposition.Get<CombatActionSource>();
            _combatAimOrigin = _testComposition.Get<CombatAimOrigin>();
            _combatCatalogTestFactory = _testComposition.Get<CombatCatalogTestFactory>();
            _combatEffectEmitter = _testComposition.Get<CombatEffectEmitter>();
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
            _combatInvulnerability = _testComposition.Get<CombatInvulnerability>();
            _combatPoseGeometry = _testComposition.Get<CombatPoseGeometry>();
            _combatPoseReader = _testComposition.Get<CombatPoseReader>();
            _livingEntityFinder = _testComposition.Get<LivingEntityFinder>();
            _teamRelation = _testComposition.Get<TeamRelation>();
            _voxelRaycast = _testComposition.Get<VoxelRaycast>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick((int)SERVER_TICK);
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _combatCatalogTestFactory.ApplyBaseline(_catalog);
            _strike = _catalog.Definitions.MeleeWeaponById((ushort)CombatActionId.Katana).StrikeActionAt(0);
            _strikeInstructionIndex = FindStrikeInstruction();
            _source = CreateCombatant(SOURCE_ID, float3.zero);
            _target = CreateCombatant(TARGET_ID, new float3(0f, 0f, 1f));
            _source.AddCombatActionTarget(TARGET_ID);
            _source.AddCombatActionState(new CombatActionState
            {
                ActionId = (ushort)CombatActionId.Katana,
                DefinitionId = _strike.Id,
                ActionInstanceId = ACTION_INSTANCE_ID,
                RequestId = REQUEST_ID
            });
        }

        [TearDown]
        public void TearDown()
        {
            _contexts.game.DestroyAllEntities();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void MissingHistoricalRecord_StrikeAndProjectileSkipThePresentTarget()
        {
            CombatHistory history = EmptyHistory();

            Assert.That(Strike(history).Count, Is.Zero);
            Assert.That(TryFindProjectile(history, out _), Is.False);
        }

        [Test]
        public void MissingHistoricalRecord_VolumeAndAimedAbilitySkipThePresentTarget()
        {
            CombatHistory history = EmptyHistory();

            Assert.That(Pick(history).Count, Is.Zero);
            Assert.That(Aim(history, JUDGED_TICK).Count, Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CurrentTick_UsesPresentPosesWithoutARecordedFrame(bool hasHistory)
        {
            ICombatHistory history = hasHistory ? EmptyHistory() : null;

            AssertTarget(Strike(history, SERVER_TICK));
            AssertTarget(Pick(history, SERVER_TICK));
            AssertTarget(Aim(history, SERVER_TICK));
            Assert.That(TryFindProjectile(history, SERVER_TICK, out ProjectileHit hit), Is.True);
            Assert.That(hit.Target, Is.SameAs(_target));
        }

        [Test]
        public void PastTick_WithoutHistorySkipsEveryTargetQuery()
        {
            Assert.That(Strike(null).Count, Is.Zero);
            Assert.That(Pick(null).Count, Is.Zero);
            Assert.That(Aim(null, JUDGED_TICK).Count, Is.Zero);
            Assert.That(TryFindProjectile(null, out _), Is.False);
        }

        [Test]
        public void PastTick_WithoutATargetRecordKeepsTheIncludedSource()
        {
            AbilityTargetBuffer targets = Pick(EmptyHistory(), JUDGED_TICK, true);

            Assert.That(targets.Count, Is.EqualTo(ONE_TARGET));
            Assert.That(targets.NetworkIdAt(0), Is.EqualTo(SOURCE_ID));
        }

        [Test]
        public void DefaultVolumeQuery_UsesPresentPosesWithoutHistory()
        {
            AssertTarget(Pick(null, SERVER_TICK, false, false));
        }

        [TestCase(false, false)]
        [TestCase(true, true)]
        public void HistoricalDeadOrProtectedTarget_IsSkippedByStrikeAndProjectile(bool wasAlive, bool wasInvulnerable)
        {
            CombatHistory history = HistoryWithTarget(wasAlive, wasInvulnerable);

            Assert.That(Strike(history).Count, Is.Zero);
            Assert.That(TryFindProjectile(history, out _), Is.False);
        }

        [TestCase(false, false)]
        [TestCase(true, true)]
        public void HistoricalDeadOrProtectedTarget_RemainsEligibleForVolumeAndAimedAbility(bool wasAlive, bool wasInvulnerable)
        {
            CombatHistory history = HistoryWithTarget(wasAlive, wasInvulnerable);
            _target.ReplacePosition(new float3(0f, 0f, 50f));

            AssertTarget(Pick(history));
            AssertTarget(Aim(history, JUDGED_TICK));
        }

        [TestCase(-16)]
        [TestCase(1)]
        public void OutsideTheRewindWindow_SkipsTargetsEvenWhenThePresentBodyIsInReach(int claimedOffset)
        {
            uint claimedTick = (uint)((int)SERVER_TICK + claimedOffset);
            CombatHistory history = new CombatHistory();
            history.BeginTick(claimedTick);
            CombatHistoryPose pose = TargetPose(true, false);
            pose.Position = new float3(0f, 0f, 50f);
            history.Record(pose);

            Assert.That(Strike(history, claimedTick).Count, Is.Zero);
            Assert.That(Pick(history, claimedTick).Count, Is.Zero);
            Assert.That(Aim(history, claimedTick).Count, Is.Zero);
            Assert.That(TryFindProjectile(history, claimedTick, out _), Is.False);
        }

        [TestCase(15, true)]
        [TestCase(16, false)]
        public void RewindBoundary_UsesARecordedBodyOnlyInsideTheWindow(int age, bool expectedHit)
        {
            uint claimedTick = SERVER_TICK - (uint)age;
            CombatHistory history = new CombatHistory();
            history.BeginTick(claimedTick);
            history.Record(TargetPose(true, false));
            _target.ReplacePosition(new float3(0f, 0f, 50f));

            Assert.That(Strike(history, claimedTick).Count > 0, Is.EqualTo(expectedHit));
            Assert.That(Pick(history, claimedTick).Count > 0, Is.EqualTo(expectedHit));
            Assert.That(Aim(history, claimedTick).Count > 0, Is.EqualTo(expectedHit));
            Assert.That(TryFindProjectile(history, claimedTick, out _), Is.EqualTo(expectedHit));
        }

        [Test]
        public void Projectile_ZeroHistoricalRotationUsesIdentityForTheBodyAnchor()
        {
            CombatHistory history = EmptyHistory();
            CombatHistoryPose pose = TargetPose(true, false);
            pose.Rotation = default;
            history.Record(pose);

            Assert.That(TryFindProjectile(history, out ProjectileHit hit), Is.True);
            Assert.That(hit.TargetPose.rot, Is.EqualTo(quaternion.identity));
            Assert.That(hit.TargetPose.pos, Is.EqualTo(pose.Position));
        }

        [Test]
        public void CurrentTick_StrikeAndProjectileCheckPresentLife()
        {
            _target.isDead = true;

            Assert.That(Strike(null, SERVER_TICK).Count, Is.Zero);
            Assert.That(TryFindProjectile(null, SERVER_TICK, out _), Is.False);
        }

        private GameEntity CreateCombatant(uint networkId, float3 position)
        {
            GameEntity entity = _contexts.game.CreateEntity();
            entity.AddNetworkId(networkId);
            entity.AddPosition(position);
            entity.AddRotation(quaternion.identity);
            entity.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            entity.AddHealth(FULL_HEALTH, FULL_HEALTH);

            return entity;
        }

        private int FindStrikeInstruction()
        {
            for (int index = 0; index < _strike.Instructions.Count; index++)
            {
                if (_strike.Instructions[index].Targeting is StrikeVolumeCombatTargetingData)
                    return index;
            }

            Assert.Fail("Katana has no strike instruction");

            return 0;
        }

        private CombatHistory EmptyHistory()
        {
            CombatHistory history = new CombatHistory();
            history.BeginTick(JUDGED_TICK);

            return history;
        }

        private CombatHistory HistoryWithTarget(bool wasAlive, bool wasInvulnerable)
        {
            CombatHistory history = EmptyHistory();
            history.Record(TargetPose(wasAlive, wasInvulnerable));

            return history;
        }

        private CombatHistoryPose TargetPose(bool wasAlive, bool wasInvulnerable)
        {
            return new CombatHistoryPose
            {
                NetworkId = TARGET_ID,
                Position = _target.position.Value,
                Rotation = quaternion.identity,
                Hitbox = new BodyHitbox(BODY_RADIUS, BODY_HEIGHT),
                IsAlive = wasAlive,
                IsInvulnerable = wasInvulnerable
            };
        }

        private AbilityTargetBuffer Strike(ICombatHistory history, uint tick = JUDGED_TICK)
        {
            CombatHitShapeDefinition volume = new CombatHitShapeDefinition(
                CombatHitShapeType.Sphere, new Vector3(0f, BODY_HEIGHT * 0.5f, 1f),
                ATTACK_RADIUS, 0f, 0f, BODY_ZONE, FULL_DAMAGE
            );
            ActionFiring firing = new ActionFiring(_source, _strike, _strikeInstructionIndex, tick, actionTriggerClockDependency: _actionTriggerClock);
            StrikeVolumeJudge judge = new StrikeVolumeJudge(_contexts.game, new EmptyWorld(), _catalog, history,
                combatActionSourceDependency: _combatActionSource,
                combatAimOriginDependency: _combatAimOrigin,
                combatEffectEmitterDependency: _combatEffectEmitter,
                combatHitQueryDependency: _combatHitQuery,
                combatInvulnerabilityDependency: _combatInvulnerability,
                combatPoseGeometryDependency: _combatPoseGeometry,
                combatPoseReaderDependency: _combatPoseReader
            );

            return judge.Strike(firing, volume, new List<GameEntity> { _target }, new ActionHitRecords(_contexts.game));
        }

        private AbilityTargetBuffer Pick(
            ICombatHistory history,
            uint tick = JUDGED_TICK,
            bool includesSource = false,
            bool hasExplicitTime = true
        )
        {
            CombatHitShape shape = new CombatHitShape(
                CombatHitShapeType.Sphere, new float3(0f, BODY_HEIGHT * 0.5f, 1f),
                0f, ATTACK_RADIUS, 0f, 0f, BODY_ZONE, FULL_DAMAGE
            );
            CombatTargetQuery query = new CombatTargetQuery(
                shape, _source, SOURCE_ID, CombatTargetSide.Everyone, includesSource, ONE_TARGET
            );

            if (hasExplicitTime)
                query = query.WithPosesAt(history, SERVER_TICK, tick);

            AbilityTargetBuffer targets = default;
            new CombatTargetPicker(new EmptyWorld(),
                combatHitQueryDependency: _combatHitQuery,
                combatPoseGeometryDependency: _combatPoseGeometry,
                combatPoseReaderDependency: _combatPoseReader,
                teamRelationDependency: _teamRelation
            ).Pick(query, new List<GameEntity> { _target }, ref targets);

            return targets;
        }

        private AbilityTargetBuffer Aim(ICombatHistory history, uint tick)
        {
            AbilityTargetBuffer targets = default;
            ActionFiring firing = new ActionFiring(_source, _strike, _strikeInstructionIndex, tick, actionTriggerClockDependency: _actionTriggerClock);
            AimedTargetFinder finder = new AimedTargetFinder(_contexts.game, new EmptyWorld(), _catalog, history,
                aimedTargetRulesDependency: _aimedTargetRules,
                combatAimOriginDependency: _combatAimOrigin,
                combatPoseReaderDependency: _combatPoseReader,
                livingEntityFinderDependency: _livingEntityFinder,
                voxelRaycastDependency: _voxelRaycast,
                teamRelation: _teamRelation
            );
            finder.Find(firing, new AimedTargetCombatTargetingData(AIM_REACH, CombatTargetSide.Everyone), ref targets);

            return targets;
        }

        private bool TryFindProjectile(ICombatHistory history, out ProjectileHit hit)
        {
            return TryFindProjectile(history, JUDGED_TICK, out hit);
        }

        private bool TryFindProjectile(ICombatHistory history, uint tick, out ProjectileHit hit)
        {
            ProjectileTargetFinder finder = new ProjectileTargetFinder(_catalog.Definitions,
                combatHitQueryDependency: _combatHitQuery,
                combatInvulnerabilityDependency: _combatInvulnerability,
                combatPoseGeometryDependency: _combatPoseGeometry,
                combatPoseReaderDependency: _combatPoseReader
            );
            float3 start = new float3(0f, BODY_HEIGHT * 0.5f, -2f);
            float3 end = new float3(0f, BODY_HEIGHT * 0.5f, 2f);

            return finder.TryFindInPast(
                start, end, PROJECTILE_RADIUS, SOURCE_ID, new List<GameEntity> { _target },
                history, SERVER_TICK, tick, out hit
            );
        }

        private void AssertTarget(AbilityTargetBuffer targets)
        {
            Assert.That(targets.Count, Is.EqualTo(ONE_TARGET));
            Assert.That(targets.NetworkIdAt(0), Is.EqualTo(TARGET_ID));
        }

        private sealed class EmptyWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition) => BlockType.Air;
            public bool IsSolid(int3 worldPosition) => false;
            public bool IsResident(int3 chunkCoordinate) => true;
        }
    }
}
