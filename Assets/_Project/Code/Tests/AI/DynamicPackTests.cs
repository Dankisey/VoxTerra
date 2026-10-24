using System.Collections.Generic;
using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Gameplay.Features.Pack.Systems;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class DynamicPackTests
    {
        private const uint TICK = 1000u;
        private const uint FIRST_PACK_ID = 2000u;
        private const uint TARGET_ID = 500u;
        private const ushort FIRST_SPECIES_ID = 1;
        private const ushort SECOND_SPECIES_ID = 2;
        private const float JOIN_DISTANCE = 16f;
        private const float LEAVE_DISTANCE = 24f;
        private const float BOUNDARY_STEP = 0.01f;
        private const float HEALTH = 60f;
        private const float OTHER_REACH = 2.5f;
        private const int COMMON_LIMIT = 1;
        private const int LARGER_LIMIT = 3;
        private const ulong CREATURES_BIT = 1UL << (int)MobFaction.Creatures;
        private const ulong HOSTILE_PLAYERS = 1UL << (int)MobFaction.Players;
        private const ulong HOSTILE_WILDLIFE = 1UL << (int)MobFaction.Wildlife;

        private readonly List<Object> _objects = new List<Object>();
        private Contexts _contexts;
        private MobBehaviourDefinition _behaviour;
        private MobSpeciesDefinition _firstSpecies;
        private MobSpeciesDefinition _secondSpecies;
        private MobSettings _settings;
        private MobBrain _brain;
        private AssignMobPacksSystem _membership;
        private RegisterPackTargetsSystem _alerts;
        private AssignPackAttackPermissionsSystem _permissions;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly MobBehaviourDefaults _mobBehaviourDefaults;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly MovementStep _movementStep = new MovementStep();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public DynamicPackTests()
        {
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _mobBehaviourDefaults = _testComposition.Get<MobBehaviourDefaults>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        public enum Difference
        {
            Locomotion,
            AttackRange,
            Swimming
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick((int)TICK);
            _contexts.game.SetNextNetworkId(FIRST_PACK_ID);
            _behaviour = Keep(_mobBehaviourDefaults.CreateWolf(null));
            _firstSpecies = CreateSpecies(FIRST_SPECIES_ID);
            _secondSpecies = CreateSpecies(SECOND_SPECIES_ID);
            _secondSpecies.ApplyBodyForAuthoring(0.4f, 1.1f);
            _settings = Keep(ScriptableObject.CreateInstance<MobSettings>());
            _settings.AddSpeciesForAuthoring(_firstSpecies);
            _settings.AddSpeciesForAuthoring(_secondSpecies);
            _brain = new MobBrain();
            PackEntityFactory packs = new PackEntityFactory(_contexts, new NetworkIdAllocator(_contexts));
            _membership = new AssignMobPacksSystem(_contexts, _settings, packs, new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>()),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>());
            _alerts = new RegisterPackTargetsSystem(_contexts, _settings, _brain, new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>()),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>(),
                teamRelationDependency: _testComposition.Get<TeamRelation>());
            _permissions = new AssignPackAttackPermissionsSystem(_contexts, _settings, _brain, new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>()),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>());
            GameEntity target = _contexts.game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.isPlayer = true;
            target.AddPosition(float3.zero);
            target.AddHealth(HEALTH, HEALTH);
            target.AddTeamId(0);
        }

        [TearDown]
        public void TearDown()
        {
            _contexts.game.DestroyAllEntities();
            _contexts.game.Reset();

            for (int index = _objects.Count - 1; index >= 0; index--)
                Object.DestroyImmediate(_objects[index]);

            _objects.Clear();
        }

        [Test]
        public void NearbySolitaryCreatures_FormOnePackAtTheJoinBoundary()
        {
            GameEntity first = CreateMob(10u, _firstSpecies, float3.zero);
            GameEntity second = CreateMob(20u, _firstSpecies, new float3(JOIN_DISTANCE, 0f, 0f));

            UpdateMembership();

            AssertTogether(first, second);
            Assert.That(_contexts.game.GetEntityWithPackId(first.mobPackId.Value), Is.Not.Null);
        }

        [Test]
        public void SeparateCreatures_OnlyJoinWithinSixteenMeters()
        {
            GameEntity first = CreateMob(10u, _firstSpecies, float3.zero);
            GameEntity second = CreateMob(20u, _firstSpecies, new float3(JOIN_DISTANCE + BOUNDARY_STEP, 0f, 0f));
            UpdateMembership();
            AssertApart(first, second);
            second.ReplacePosition(new float3(JOIN_DISTANCE, 0f, 0f));

            UpdateMembership();

            AssertTogether(first, second);
        }

        [Test]
        public void JoinedCreatures_KeepTheirPackUntilBeyondTwentyFourMeters()
        {
            GameEntity first = CreateMob(10u, _firstSpecies, float3.zero);
            GameEntity second = CreateMob(20u, _firstSpecies, new float3(JOIN_DISTANCE, 0f, 0f));
            UpdateMembership();
            uint originalPack = first.mobPackId.Value;
            second.ReplacePosition(new float3(LEAVE_DISTANCE, 0f, 0f));
            UpdateMembership();
            AssertTogether(first, second);
            Assert.That(first.mobPackId.Value, Is.EqualTo(originalPack));
            second.ReplacePosition(new float3(LEAVE_DISTANCE + BOUNDARY_STEP, 0f, 0f));
            UpdateMembership();
            AssertApart(first, second);
            second.ReplacePosition(new float3(JOIN_DISTANCE + 1f, 0f, 0f));
            UpdateMembership();
            AssertApart(first, second);
            second.ReplacePosition(new float3(JOIN_DISTANCE, 0f, 0f));

            UpdateMembership();

            AssertTogether(first, second);
        }

        [Test]
        public void VerticalSeparation_UsesTheSameJoinAndLeaveDistances()
        {
            GameEntity first = CreateMob(10u, _firstSpecies, float3.zero);
            GameEntity second = CreateMob(20u, _firstSpecies, new float3(0f, JOIN_DISTANCE + BOUNDARY_STEP, 0f));
            UpdateMembership();
            AssertApart(first, second);
            second.ReplacePosition(new float3(0f, JOIN_DISTANCE, 0f));
            UpdateMembership();
            AssertTogether(first, second);
            second.ReplacePosition(new float3(0f, LEAVE_DISTANCE, 0f));
            UpdateMembership();
            AssertTogether(first, second);
            second.ReplacePosition(new float3(0f, LEAVE_DISTANCE + BOUNDARY_STEP, 0f));

            UpdateMembership();

            AssertApart(first, second);
        }

        [Test]
        public void CompatibleDifferentSpecies_JoinDespiteDifferentActualBodies()
        {
            GameEntity first = CreateMob(10u, _firstSpecies, float3.zero);
            GameEntity second = CreateMob(20u, _secondSpecies, new float3(1f, 0f, 0f));
            Assert.That(first.capsuleShape.Radius, Is.Not.EqualTo(second.capsuleShape.Radius));
            Assert.That(first.capsuleShape.Height, Is.Not.EqualTo(second.capsuleShape.Height));

            UpdateMembership();

            AssertTogether(first, second);
        }

        [TestCase(Difference.Locomotion)]
        [TestCase(Difference.AttackRange)]
        [TestCase(Difference.Swimming)]
        public void DifferentMovementOrReach_StillJoinOneRoamingPack(Difference difference)
        {
            GameEntity first = CreateMob(10u, _firstSpecies, float3.zero);
            ApplyDifference(difference);
            GameEntity second = CreateMob(20u, _secondSpecies, new float3(1f, 0f, 0f));

            UpdateMembership();

            AssertTogether(first, second);
        }

        [Test]
        public void HostileFactions_DoNotJoinEvenWhenTouching()
        {
            GameEntity first = CreateMob(10u, _firstSpecies, float3.zero);
            GameEntity second = CreateMob(20u, _secondSpecies, new float3(1f, 0f, 0f));
            first.ReplaceMobFaction(MobFaction.Creatures, 0UL, HOSTILE_PLAYERS | HOSTILE_WILDLIFE);
            second.ReplaceMobFaction(MobFaction.Wildlife, 0UL, HOSTILE_PLAYERS | CREATURES_BIT);

            UpdateMembership();

            AssertApart(first, second);
        }

        [Test]
        public void SameFaction_WithDifferentPvpTeamsStillJoinsOnePack()
        {
            GameEntity first = CreateMob(10u, _firstSpecies, float3.zero);
            GameEntity second = CreateMob(20u, _firstSpecies, new float3(1f, 0f, 0f));
            second.ReplaceTeamId(0);

            UpdateMembership();

            AssertTogether(first, second);
            Assert.That(first.teamId.Value, Is.Not.EqualTo(second.teamId.Value));
            Assert.That(first.mobFaction.Value, Is.EqualTo(second.mobFaction.Value));
        }

        [Test]
        public void TwoGroups_MergeWhenTheyBecomeNeighborsAndSplitWhenTheySeparate()
        {
            GameEntity first = CreateMob(10u, _firstSpecies, float3.zero);
            GameEntity firstNeighbor = CreateMob(11u, _firstSpecies, new float3(1f, 0f, 0f));
            GameEntity second = CreateMob(20u, _firstSpecies, new float3(40f, 0f, 0f));
            GameEntity secondNeighbor = CreateMob(21u, _firstSpecies, new float3(41f, 0f, 0f));
            UpdateMembership();
            AssertTogether(first, firstNeighbor);
            AssertTogether(second, secondNeighbor);
            AssertApart(first, second);
            second.ReplacePosition(new float3(15f, 0f, 0f));
            secondNeighbor.ReplacePosition(new float3(16f, 0f, 0f));
            UpdateMembership();
            AssertTogether(first, second);
            AssertTogether(first, secondNeighbor);
            second.ReplacePosition(new float3(40f, 0f, 0f));
            secondNeighbor.ReplacePosition(new float3(41f, 0f, 0f));

            UpdateMembership();

            AssertTogether(first, firstNeighbor);
            AssertTogether(second, secondNeighbor);
            AssertApart(first, second);
        }

        [Test]
        public void ReversedEntityCreation_PreservesTheSamePackAssignment()
        {
            uint[] forward = RecordMembership(false);
            uint[] reversed = RecordMembership(true);

            Assert.That(reversed, Is.EqualTo(forward));
        }

        [Test]
        public void MergedAlert_PreservesItsOriginalObservationTick()
        {
            GameEntity first = CreateMob(10u, _firstSpecies, float3.zero);
            GameEntity firstNeighbor = CreateMob(11u, _firstSpecies, new float3(1f, 0f, 0f));
            GameEntity second = CreateMob(20u, _secondSpecies, new float3(40f, 0f, 0f));
            CreateMob(21u, _secondSpecies, new float3(41f, 0f, 0f));
            UpdateMembership();
            GameEntity firstPack = _contexts.game.GetEntityWithPackId(first.mobPackId.Value);
            GameEntity secondPack = _contexts.game.GetEntityWithPackId(second.mobPackId.Value);
            uint olderTick = TICK - 20u;
            uint newerTick = TICK - 10u;
            float3 observedPosition = new float3(5f, 0f, 5f);
            firstPack.AddPackTarget(TARGET_ID, float3.zero, olderTick, false);
            secondPack.AddPackTarget(TARGET_ID, observedPosition, newerTick, false);
            second.ReplacePosition(new float3(15f, 0f, 0f));

            UpdateMembership();

            AssertTogether(first, second);
            AssertTogether(first, firstNeighbor);
            GameEntity merged = _contexts.game.GetEntityWithPackId(first.mobPackId.Value);
            Assert.That(merged.packTarget.SeenAtTick, Is.EqualTo(newerTick), "Merging does not count as a new sighting");
            Assert.That(merged.packTarget.Position, Is.EqualTo(observedPosition));
        }

        [Test]
        public void SplitAlert_RetainsItsAgeInBothResultingPacks()
        {
            GameEntity first = CreateMob(10u, _firstSpecies, float3.zero);
            GameEntity second = CreateMob(20u, _firstSpecies, new float3(1f, 0f, 0f));
            GameEntity third = CreateMob(30u, _firstSpecies, new float3(2f, 0f, 0f));
            GameEntity fourth = CreateMob(40u, _firstSpecies, new float3(3f, 0f, 0f));
            UpdateMembership();
            uint observedAt = TICK - 10u;
            _contexts.game.GetEntityWithPackId(first.mobPackId.Value).AddPackTarget(TARGET_ID, float3.zero, observedAt, false);
            third.ReplacePosition(new float3(50f, 0f, 0f));
            fourth.ReplacePosition(new float3(51f, 0f, 0f));

            UpdateMembership();

            AssertTogether(first, second);
            AssertTogether(third, fourth);
            AssertApart(first, third);
            Assert.That(_contexts.game.GetEntityWithPackId(first.mobPackId.Value).packTarget.SeenAtTick, Is.EqualTo(observedAt));
            Assert.That(_contexts.game.GetEntityWithPackId(third.mobPackId.Value).packTarget.SeenAtTick, Is.EqualTo(observedAt));
        }

        [Test]
        public void SplitDuringAMerge_DoesNotGiveTheDetachedBranchTheOtherPacksNewerMemory()
        {
            GameEntity moving = CreateMob(10u, _firstSpecies, float3.zero);
            GameEntity detached = CreateMob(11u, _firstSpecies, new float3(1f, 0f, 0f));
            GameEntity other = CreateMob(20u, _firstSpecies, new float3(40f, 0f, 0f));
            CreateMob(21u, _firstSpecies, new float3(41f, 0f, 0f));
            UpdateMembership();
            uint olderTick = TICK - 20u;
            uint newerTick = TICK - 10u;
            _contexts.game.GetEntityWithPackId(moving.mobPackId.Value).AddPackTarget(TARGET_ID, float3.zero, olderTick, false);
            _contexts.game.GetEntityWithPackId(other.mobPackId.Value).AddPackTarget(TARGET_ID, new float3(40f, 0f, 0f), newerTick, false);
            moving.ReplacePosition(new float3(40.5f, 0f, 0f));

            UpdateMembership();

            AssertTogether(moving, other);
            AssertApart(moving, detached);
            Assert.That(_contexts.game.GetEntityWithPackId(moving.mobPackId.Value).packTarget.SeenAtTick, Is.EqualTo(newerTick));
            Assert.That(_contexts.game.GetEntityWithPackId(detached.mobPackId.Value).packTarget.SeenAtTick, Is.EqualTo(olderTick));
        }

        [Test]
        public void ExpiredAlert_IsNotRenewedByAMergeOrRestoredAsAPersonalTarget()
        {
            GameEntity first = CreateMob(10u, _firstSpecies, float3.zero);
            CreateMob(11u, _firstSpecies, new float3(1f, 0f, 0f));
            GameEntity second = CreateMob(20u, _firstSpecies, new float3(40f, 0f, 0f));
            CreateMob(21u, _firstSpecies, new float3(41f, 0f, 0f));
            UpdateMembership();
            uint expiredObservation = TICK - (uint)_behaviour.ForgetTargetAfterTicks - 1u;
            _contexts.game.GetEntityWithPackId(second.mobPackId.Value).AddPackTarget(TARGET_ID, float3.zero, expiredObservation, false);
            second.ReplacePosition(new float3(15f, 0f, 0f));
            UpdateMembership();
            DecideMobBehaviourSystem decide = new DecideMobBehaviourSystem(_contexts, _settings, _brain, new WorldSeed(),
                bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>(),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobAttackerHistoryDependency: _testComposition.Get<MobAttackerHistory>(),
                mobAttackStarterDependency: _testComposition.Get<MobAttackStarter>(),
                mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packAttackPermissionRulesDependency: _testComposition.Get<PackAttackPermissionRules>(),
                teamRelationDependency: _testComposition.Get<TeamRelation>(),
                characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                grabActionFinderDependency: new GrabActionFinder(),
                strikeVolumeFinderDependency: _testComposition.Get<StrikeVolumeFinder>(),
                movementStepDependency: _movementStep
            );

            decide.Execute();

            Assert.That(first.hasMobTarget, Is.False);
            Assert.That(second.hasMobTarget, Is.False);
        }

        [Test]
        public void MixedSpecies_ShareOneLimitAndOneFairRound()
        {
            _firstSpecies.WithPackAttackLimit(COMMON_LIMIT);
            _secondSpecies.WithPackAttackLimit(LARGER_LIMIT);
            List<GameEntity> members = new List<GameEntity>
            {
                HuntingMob(10u, _firstSpecies, 1f),
                HuntingMob(20u, _secondSpecies, 2f),
                HuntingMob(30u, _firstSpecies, 3f),
                HuntingMob(40u, _secondSpecies, 4f)
            };
            UpdateMembership();
            HashSet<uint> served = new HashSet<uint>();

            for (int round = 0; round < members.Count; round++)
            {
                _permissions.Execute();
                Assert.That(PermissionCount(members), Is.EqualTo(COMMON_LIMIT), "K is shared by the whole compatible pack");
                Assert.That(_contexts.game.GetGroup(GameMatcher.PackAttackCursor).count, Is.EqualTo(1));

                foreach (GameEntity mob in members)
                {
                    if (mob.hasPackAttackPermission == false)
                        continue;

                    Assert.That(served.Add(mob.networkId.Value), Is.True, "A member repeated its attack before a full round");
                    mob.ReplaceCombatActionState(new CombatActionState { ActionId = (ushort)CombatActionId.CreatureAttack });
                }

                _permissions.Cleanup();

                foreach (GameEntity mob in members)
                    mob.ReplaceCombatActionState(_combatActionStateMachine.Idle);

                _contexts.game.ReplaceSimulationTick((int)TICK + round + 1);
            }

            Assert.That(served.Count, Is.EqualTo(members.Count));
        }

        [Test]
        public void MergedRunningAttacks_AreKeptAndPreventNewStartsUntilBelowTheCommonLimit()
        {
            const int LIMIT = 2;
            _firstSpecies.WithPackAttackLimit(LIMIT);
            List<GameEntity> members = new List<GameEntity>
            {
                HuntingMob(10u, _firstSpecies, 1f),
                HuntingMob(11u, _firstSpecies, 2f),
                HuntingMob(12u, _firstSpecies, 3f),
                HuntingMob(20u, _firstSpecies, 40f),
                HuntingMob(21u, _firstSpecies, 41f),
                HuntingMob(22u, _firstSpecies, 42f)
            };
            float3 secondTargetPosition = new float3(0f, 0f, 40f);

            for (int index = 3; index < members.Count; index++)
                members[index].ReplaceMobTarget(TARGET_ID, secondTargetPosition, TICK, false);

            UpdateMembership();
            GameEntity[] active = { members[0], members[1], members[3], members[4] };

            foreach (GameEntity mob in active)
            {
                Assert.That(mob.hasPackAttackPermission, Is.True);
                mob.ReplaceCombatActionState(new CombatActionState { ActionId = (ushort)CombatActionId.CreatureAttack });
            }

            _permissions.Cleanup();

            for (int index = 3; index < members.Count; index++)
                members[index].ReplacePosition(new float3(0f, 0f, index + 1f));

            UpdateMembership();
            AssertTogether(members[0], members[3]);
            Assert.That(PermissionCount(members), Is.EqualTo(active.Length));
            Assert.That(members[2].hasPackAttackPermission, Is.False);
            Assert.That(members[5].hasPackAttackPermission, Is.False);

            foreach (GameEntity mob in active)
            {
                Assert.That(mob.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.CreatureAttack));
                Assert.That(mob.packAttackPermission.HasStarted, Is.True);
                Assert.That(mob.packAttackPermission.GrantedAtTick, Is.EqualTo(TICK), "Merging does not extend an old attack deadline");
            }

            active[0].ReplaceCombatActionState(_combatActionStateMachine.Idle);
            _permissions.Execute();
            Assert.That(PermissionCount(members), Is.EqualTo(3));
            active[1].ReplaceCombatActionState(_combatActionStateMachine.Idle);
            _permissions.Execute();
            Assert.That(PermissionCount(members), Is.EqualTo(LIMIT));
            Assert.That(members[2].hasPackAttackPermission, Is.False, "No new slot while active == K");
            active[2].ReplaceCombatActionState(_combatActionStateMachine.Idle);

            _permissions.Execute();

            Assert.That(PermissionCount(members), Is.EqualTo(LIMIT));
            Assert.That(active[3].packAttackPermission.HasStarted, Is.True);
        }

        [Test]
        public void MergedApproachPermissions_RespectTheCommonLimitWithoutRenewingTheirDeadline()
        {
            const int LIMIT = 2;
            _firstSpecies.WithPackAttackLimit(LIMIT);
            List<GameEntity> members = new List<GameEntity>
            {
                HuntingMob(10u, _firstSpecies, 1f),
                HuntingMob(11u, _firstSpecies, 2f),
                HuntingMob(20u, _firstSpecies, 40f),
                HuntingMob(21u, _firstSpecies, 41f)
            };

            for (int index = 2; index < members.Count; index++)
                members[index].ReplaceMobTarget(TARGET_ID, new float3(0f, 0f, 40f), TICK, false);

            UpdateMembership();
            Assert.That(PermissionCount(members), Is.EqualTo(members.Count));
            _contexts.game.ReplaceSimulationTick((int)TICK + 10);

            for (int index = 2; index < members.Count; index++)
            {
                members[index].ReplacePosition(new float3(0f, 0f, index + 1f));
                members[index].ReplaceMobTarget(TARGET_ID, float3.zero, TICK, false);
            }

            UpdateMembership();

            AssertTogether(members[0], members[2]);
            Assert.That(PermissionCount(members), Is.EqualTo(LIMIT));

            foreach (GameEntity mob in members)
            {
                if (mob.hasPackAttackPermission == false)
                    continue;

                Assert.That(mob.packAttackPermission.GrantedAtTick, Is.EqualTo(TICK));
                Assert.That(mob.packAttackPermission.HasStarted, Is.False);
            }
        }

        [Test]
        public void FinishedShortAttack_DoesNotGetItsOldApproachLeaseBackAfterAMerge()
        {
            _firstSpecies.WithPackAttackLimit(COMMON_LIMIT);
            GameEntity first = HuntingMob(10u, _firstSpecies, 1f);
            GameEntity waiting = HuntingMob(11u, _firstSpecies, 2f);
            GameEntity other = CreateMob(20u, _firstSpecies, new float3(0f, 0f, 40f));
            GameEntity otherNeighbor = CreateMob(21u, _firstSpecies, new float3(0f, 0f, 41f));
            UpdateMembership();
            Assert.That(first.hasPackAttackPermission, Is.True);
            first.ReplaceCombatActionState(new CombatActionState { ActionId = (ushort)CombatActionId.CreatureAttack });
            _permissions.Cleanup();
            Assert.That(first.packAttackPermission.HasStarted, Is.True);
            first.ReplaceCombatActionState(_combatActionStateMachine.Idle);
            other.ReplacePosition(new float3(0f, 0f, 3f));
            otherNeighbor.ReplacePosition(new float3(0f, 0f, 4f));
            other.AddMobTarget(TARGET_ID, float3.zero, TICK, false);
            otherNeighbor.AddMobTarget(TARGET_ID, float3.zero, TICK, false);

            UpdateMembership();

            AssertTogether(first, other);
            Assert.That(first.hasPackAttackPermission, Is.False, "HasStarted survives membership changes and closes the old permission");
            Assert.That(waiting.hasPackAttackPermission, Is.True, "Merging preserves the shared round position after the last start");
        }

        private MobSpeciesDefinition CreateSpecies(ushort id)
        {
            MobSpeciesDefinition species = Keep(_mobSpeciesDefinitionCreator.Create(id, null));
            species.ApplyBehaviourForAuthoring(_behaviour);

            return species;
        }

        private GameEntity CreateMob(uint id, MobSpeciesDefinition species, float3 position)
        {
            GameEntity mob = _contexts.game.CreateEntity();
            mob.AddNetworkId(id);
            mob.isMob = true;
            mob.AddMobPackId(MobSpawn.NO_PACK);
            mob.AddMobSpeciesId(species.Id);
            mob.AddMobFaction(MobFaction.Creatures, 0UL, HOSTILE_PLAYERS);
            mob.AddPosition(position);
            mob.AddRotation(quaternion.identity);
            mob.AddCapsuleShape(species.Radius, species.Height);
            mob.AddHealth(HEALTH, HEALTH);
            mob.AddTeamId(CombatTeams.CREATURES);
            mob.AddMobBehaviourState(species.Behaviour.IndexOfKey(MobBehaviourDefaults.CHASE), TICK, TICK);
            mob.AddCombatActionState(_combatActionStateMachine.Idle);
            mob.isCanPerformCombatActions = true;
            mob.isCanPerformLandOnlyActions = true;

            return mob;
        }

        private GameEntity HuntingMob(uint id, MobSpeciesDefinition species, float distance)
        {
            GameEntity mob = CreateMob(id, species, new float3(0f, 0f, distance));
            mob.AddMobTarget(TARGET_ID, float3.zero, TICK, false);

            return mob;
        }

        private void ApplyDifference(Difference difference)
        {
            switch (difference)
            {
                case Difference.Locomotion:
                    _secondSpecies.ApplyFlightForAuthoring(1.5f, 3f, 12f);
                    break;

                case Difference.AttackRange:
                    _secondSpecies.WithAttacks(new MobAttackOption(null, OTHER_REACH));
                    break;

                case Difference.Swimming:
                    _secondSpecies.ApplyCanSwimForAuthoring(false);
                    break;
            }
        }

        private void UpdateMembership()
        {
            _membership.Execute();
            _alerts.Execute();
            _permissions.Execute();
            _permissions.Cleanup();
            _membership.Cleanup();
        }

        private uint[] RecordMembership(bool reverse)
        {
            Contexts contexts = new Contexts();
            contexts.game.SetSimulationTick((int)TICK);
            contexts.game.SetNextNetworkId(FIRST_PACK_ID);
            uint[] ids = { 10u, 20u, 30u, 40u };

            for (int index = 0; index < ids.Length; index++)
            {
                int selected = reverse ? ids.Length - index - 1 : index;
                GameEntity mob = contexts.game.CreateEntity();
                mob.AddNetworkId(ids[selected]);
                mob.isMob = true;
                mob.AddMobPackId(MobSpawn.NO_PACK);
                mob.AddMobSpeciesId(FIRST_SPECIES_ID);
                mob.AddMobFaction(MobFaction.Creatures, 0UL, HOSTILE_PLAYERS);
                mob.AddPosition(new float3(selected < 2 ? selected : 40f + selected, 0f, 0f));
                mob.AddRotation(quaternion.identity);
                mob.AddCapsuleShape(_firstSpecies.Radius, _firstSpecies.Height);
                mob.AddHealth(HEALTH, HEALTH);
                mob.AddTeamId(CombatTeams.CREATURES);
                mob.AddMobBehaviourState(_behaviour.IndexOfKey(MobBehaviourDefaults.CHASE), TICK, TICK);
            }

            PackEntityFactory packs = new PackEntityFactory(contexts, new NetworkIdAllocator(contexts));
            AssignMobPacksSystem membership = new AssignMobPacksSystem(contexts, _settings, packs, new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>()),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>());
            membership.Execute();
            uint[] assignment = new uint[ids.Length];

            for (int index = 0; index < ids.Length; index++)
                assignment[index] = contexts.game.GetEntityWithNetworkId(ids[index]).mobPackId.Value;

            Assert.That(assignment[0], Is.Not.EqualTo(MobSpawn.NO_PACK));
            Assert.That(assignment[1], Is.EqualTo(assignment[0]));
            Assert.That(assignment[2], Is.Not.EqualTo(MobSpawn.NO_PACK));
            Assert.That(assignment[3], Is.EqualTo(assignment[2]));
            Assert.That(assignment[2], Is.Not.EqualTo(assignment[0]));

            contexts.game.DestroyAllEntities();
            contexts.game.Reset();

            return assignment;
        }

        private T Keep<T>(T value) where T : Object
        {
            _objects.Add(value);

            return value;
        }

        private void AssertTogether(GameEntity first, GameEntity second)
        {
            Assert.That(first.mobPackId.Value, Is.Not.EqualTo(MobSpawn.NO_PACK));
            Assert.That(second.mobPackId.Value, Is.EqualTo(first.mobPackId.Value));
        }

        private void AssertApart(GameEntity first, GameEntity second)
        {
            bool sharesPack = first.mobPackId.Value != MobSpawn.NO_PACK && first.mobPackId.Value == second.mobPackId.Value;

            Assert.That(sharesPack, Is.False);
        }

        private int PermissionCount(List<GameEntity> members)
        {
            int count = 0;

            foreach (GameEntity mob in members)
            {
                if (mob.hasPackAttackPermission)
                    count++;
            }

            return count;
        }
    }
}
