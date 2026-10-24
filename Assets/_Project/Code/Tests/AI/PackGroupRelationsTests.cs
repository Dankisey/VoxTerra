using System.Collections.Generic;
using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Gameplay.Features.Pack.Systems;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class PackGroupRelationsTests
    {
        private const uint TICK = 1000u;
        private const uint FIRST_PACK_ID = 2000u;
        private const uint TARGET_ID = 500u;
        private const ushort SPECIES_ID = 1;
        private const byte FIRST_TEAM = 1;
        private const byte SECOND_TEAM = 2;
        private const byte THIRD_TEAM = 3;
        private const byte TARGET_TEAM = 0;
        private const float HEALTH = 60f;
        private const float PAIR_DISTANCE = 1f;
        private const float NEIGHBOR_DISTANCE = 15f;
        private const float DISTANT_POSITION = 40f;
        private const float HELD_DISTANCE = 20f;
        private const int ATTACK_LIMIT = 1;
        private const MobFactionRelation UNKNOWN_RELATION = (MobFactionRelation)99;
        private const ulong CREATURES_BIT = 1UL << (int)MobFaction.Creatures;
        private const ulong PLAYERS_BIT = 1UL << (int)MobFaction.Players;

        private Contexts _contexts;
        private MobBehaviourDefinition _behaviour;
        private MobSpeciesDefinition _species;
        private MobSettings _settings;
        private DirectedRelations _relations;
        private AssignMobPacksSystem _membership;
        private RegisterPackTargetsSystem _alerts;
        private AssignPackAttackPermissionsSystem _permissions;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly MobBehaviourDefaults _mobBehaviourDefaults;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PackGroupRelationsTests()
        {
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _mobBehaviourDefaults = _testComposition.Get<MobBehaviourDefaults>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = CreateContexts();
            _behaviour = _mobBehaviourDefaults.CreateWolf(null);
            _species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, null).WithPackAttackLimit(ATTACK_LIMIT);
            _species.ApplyBehaviourForAuthoring(_behaviour);
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_species);
            _relations = new DirectedRelations();
            PackEntityFactory packs = new PackEntityFactory(_contexts, new NetworkIdAllocator(_contexts));
            MobBrain brain = new MobBrain();
            _membership = new AssignMobPacksSystem(_contexts, _settings, packs, _relations, packGroupRulesDependency: _testComposition.Get<PackGroupRules>());
            _alerts = new RegisterPackTargetsSystem(_contexts, _settings, brain, _relations,
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>(),
                teamRelationDependency: _testComposition.Get<TeamRelation>()
            );
            _permissions = new AssignPackAttackPermissionsSystem(_contexts, _settings, brain, _relations,
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>()
            );
        }

        [TearDown]
        public void TearDown()
        {
            _contexts.game.DestroyAllEntities();
            _contexts.game.Reset();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_behaviour);
        }

        [Test]
        public void DefaultRelations_UseFactionRowsIndependentlyOfPvpTeams()
        {
            GameEntity first = CreateMob(10u, FIRST_TEAM, float3.zero);
            GameEntity second = CreateMob(20u, SECOND_TEAM, new float3(PAIR_DISTANCE, 0f, 0f));
            FactionPackGroupRelations relations = new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>());
            Assert.That(relations.GetRelation(first, second), Is.EqualTo(MobFactionRelation.Neutral));
            first.ReplaceMobFaction(MobFaction.Creatures, CREATURES_BIT, PLAYERS_BIT);
            Assert.That(relations.GetRelation(first, second), Is.EqualTo(MobFactionRelation.Friendly));
            second.RemoveTeamId();
            Assert.That(relations.GetRelation(first, second), Is.EqualTo(MobFactionRelation.Friendly));
            second.RemoveMobFaction();
            Assert.That(relations.GetRelation(first, second), Is.EqualTo(MobFactionRelation.Hostile));
            first.RemoveMobFaction();

            Assert.That(relations.GetRelation(first, second), Is.EqualTo(MobFactionRelation.Hostile));
        }

        [Test]
        public void DefaultRelations_KeepSameFactionMembershipAndConfiguredPlayerTargets()
        {
            GameEntity first = CreateMob(10u, FIRST_TEAM, float3.zero);
            GameEntity second = CreateMob(20u, SECOND_TEAM, new float3(PAIR_DISTANCE, 0f, 0f));
            first.AddMobSight(TARGET_ID, float3.zero);
            FactionPackGroupRelations relations = new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>());
            PackEntityFactory packs = new PackEntityFactory(_contexts, new NetworkIdAllocator(_contexts));
            MobBrain brain = new MobBrain();
            AssignMobPacksSystem membership = new AssignMobPacksSystem(_contexts, _settings, packs, relations, packGroupRulesDependency: _testComposition.Get<PackGroupRules>());
            RegisterPackTargetsSystem alerts = new RegisterPackTargetsSystem(_contexts, _settings, brain, relations,
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>(),
                teamRelationDependency: _testComposition.Get<TeamRelation>()
            );
            AssignPackAttackPermissionsSystem permissions = new AssignPackAttackPermissionsSystem(_contexts, _settings, brain, relations,
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>()
            );

            membership.Execute();
            alerts.Execute();
            permissions.Execute();

            AssertTogether(first, second);
            GameEntity pack = _contexts.game.GetEntityWithPackId(first.mobPackId.Value);
            Assert.That(pack.packTarget.NetworkId, Is.EqualTo(TARGET_ID));
            Assert.That(first.hasPackAttackPermission, Is.True);
            second.ReplaceMobFaction(MobFaction.Wildlife, 0UL, CREATURES_BIT);

            membership.Execute();

            AssertApart(first, second);
        }

        [TestCase(MobFactionRelation.Friendly, MobFactionRelation.Friendly)]
        [TestCase(MobFactionRelation.Friendly, MobFactionRelation.Neutral)]
        [TestCase(MobFactionRelation.Neutral, MobFactionRelation.Friendly)]
        [TestCase(MobFactionRelation.Neutral, MobFactionRelation.Neutral)]
        public void MutuallyNonHostileGroups_JoinAcrossDifferentTeams(MobFactionRelation forward, MobFactionRelation backward)
        {
            GameEntity first = CreateMob(10u, FIRST_TEAM, float3.zero);
            GameEntity second = CreateMob(20u, SECOND_TEAM, new float3(PAIR_DISTANCE, 0f, 0f));
            _relations.Set(10u, 20u, forward);
            _relations.Set(20u, 10u, backward);

            UpdatePack();

            AssertTogether(first, second);
            Assert.That(first.teamId.Value, Is.EqualTo(FIRST_TEAM));
            Assert.That(second.teamId.Value, Is.EqualTo(SECOND_TEAM));
        }

        [TestCase(MobFactionRelation.Hostile, MobFactionRelation.Hostile)]
        [TestCase(MobFactionRelation.Hostile, MobFactionRelation.Friendly)]
        [TestCase(MobFactionRelation.Friendly, MobFactionRelation.Hostile)]
        [TestCase(MobFactionRelation.Hostile, MobFactionRelation.Neutral)]
        [TestCase(MobFactionRelation.Neutral, MobFactionRelation.Hostile)]
        [TestCase(UNKNOWN_RELATION, MobFactionRelation.Friendly)]
        [TestCase(MobFactionRelation.Neutral, UNKNOWN_RELATION)]
        [TestCase(UNKNOWN_RELATION, UNKNOWN_RELATION)]
        public void HostilityInEitherDirection_PreventsJoining(MobFactionRelation forward, MobFactionRelation backward)
        {
            GameEntity first = CreateMob(10u, FIRST_TEAM, float3.zero);
            GameEntity second = CreateMob(20u, SECOND_TEAM, new float3(PAIR_DISTANCE, 0f, 0f));
            _relations.Set(10u, 20u, forward);
            _relations.Set(20u, 10u, backward);

            UpdatePack();

            AssertApart(first, second);
            Assert.That(_contexts.game.GetGroup(GameMatcher.PackId).count, Is.EqualTo(0));
        }

        [Test]
        public void ForwardHostility_RegistersATargetEvenWhenItIsNeutralTowardThePack()
        {
            GameEntity observer = CreateMob(10u, FIRST_TEAM, float3.zero);
            CreateMob(20u, FIRST_TEAM, new float3(PAIR_DISTANCE, 0f, 0f));
            UpdatePack();
            _relations.Set(TARGET_ID, 10u, MobFactionRelation.Neutral);
            _relations.Set(TARGET_ID, 20u, MobFactionRelation.Neutral);
            observer.AddMobSight(TARGET_ID, float3.zero);

            _alerts.Execute();
            _permissions.Execute();

            GameEntity pack = _contexts.game.GetEntityWithPackId(observer.mobPackId.Value);
            Assert.That(pack.hasPackTarget, Is.True);
            Assert.That(pack.packTarget.NetworkId, Is.EqualTo(TARGET_ID));
            Assert.That(pack.packTarget.SeenAtTick, Is.EqualTo(TICK));
            Assert.That(observer.hasPackAttackPermission, Is.True);
        }

        [Test]
        public void NeutralMiddleGroup_CannotBridgeHostileDistantEndpoints()
        {
            GameEntity first = CreateMob(10u, FIRST_TEAM, float3.zero);
            GameEntity middle = CreateMob(20u, SECOND_TEAM, new float3(NEIGHBOR_DISTANCE, 0f, 0f));
            GameEntity last = CreateMob(30u, THIRD_TEAM, new float3(NEIGHBOR_DISTANCE * 2f, 0f, 0f));
            SetNeutralChain(_relations);

            UpdatePack();

            AssertTogether(first, middle);
            AssertApart(first, last);
            Assert.That(last.mobPackId.Value, Is.EqualTo(MobSpawn.NO_PACK));
            Assert.That(_contexts.game.GetGroup(GameMatcher.PackId).count, Is.EqualTo(1));
        }

        [Test]
        public void ReversedCreation_PreservesTheSameRelationLimitedMembership()
        {
            uint[] forward = RecordMembership(false);
            uint[] backward = RecordMembership(true);

            Assert.That(backward, Is.EqualTo(forward));
        }

        [Test]
        public void NewHostility_SplitsAnExistingPackInsideItsLeaveDistance()
        {
            GameEntity first = CreateMob(10u, FIRST_TEAM, float3.zero);
            GameEntity second = CreateMob(20u, SECOND_TEAM, new float3(PAIR_DISTANCE, 0f, 0f));
            _relations.SetMutual(10u, 20u, MobFactionRelation.Neutral);
            UpdatePack();
            AssertTogether(first, second);
            second.ReplacePosition(new float3(HELD_DISTANCE, 0f, 0f));
            UpdatePack();
            AssertTogether(first, second);
            _relations.Set(20u, 10u, MobFactionRelation.Hostile);
            _contexts.game.ReplaceSimulationTick((int)TICK + 1);

            UpdatePack();

            AssertApart(first, second);
            Assert.That(first.mobPackId.Value, Is.Not.EqualTo(MobSpawn.NO_PACK));
            Assert.That(second.mobPackId.Value, Is.Not.EqualTo(MobSpawn.NO_PACK));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InheritedTarget_IsRejectedByANeutralMemberEvenWithoutBehaviourState(bool withoutState)
        {
            GameEntity first = CreateMob(10u, FIRST_TEAM, float3.zero);
            GameEntity veto = CreateMob(11u, FIRST_TEAM, new float3(PAIR_DISTANCE, 0f, 0f));
            GameEntity donor = CreateMob(20u, FIRST_TEAM, new float3(DISTANT_POSITION, 0f, 0f));
            CreateMob(21u, FIRST_TEAM, new float3(DISTANT_POSITION + PAIR_DISTANCE, 0f, 0f));
            UpdatePack();
            GameEntity source = _contexts.game.GetEntityWithPackId(donor.mobPackId.Value);
            source.AddPackTarget(TARGET_ID, float3.zero, TICK - 10u, false);
            donor.ReplacePosition(new float3(PAIR_DISTANCE * 2f, 0f, 0f));
            _relations.Set(veto.networkId.Value, TARGET_ID, MobFactionRelation.Neutral);

            if (withoutState)
                veto.RemoveMobBehaviourState();

            _membership.Execute();
            AssertTogether(first, donor);
            Assert.That(donor.hasMobPackChangedEvent, Is.True, "The target must transfer from the old pack");

            _alerts.Execute();

            GameEntity destination = _contexts.game.GetEntityWithPackId(first.mobPackId.Value);
            Assert.That(destination.hasPackTarget, Is.False, "The shared target must be hostile to every member");
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void FreshSightOrAttack_IsRejectedByANeutralMemberEvenWithoutBehaviourState(bool fromAttack, bool withoutState)
        {
            GameEntity observer = CreateMob(10u, FIRST_TEAM, float3.zero);
            GameEntity veto = CreateMob(20u, FIRST_TEAM, new float3(PAIR_DISTANCE, 0f, 0f));
            UpdatePack();
            _relations.Set(veto.networkId.Value, TARGET_ID, MobFactionRelation.Neutral);

            if (withoutState)
                veto.RemoveMobBehaviourState();

            if (fromAttack)
                observer.AddMobAttackedBy(TARGET_ID, float3.zero, TICK, false);
            else
                observer.AddMobSight(TARGET_ID, float3.zero);

            _alerts.Execute();

            GameEntity pack = _contexts.game.GetEntityWithPackId(observer.mobPackId.Value);
            Assert.That(pack.hasPackTarget, Is.False);
        }

        [Test]
        public void NeutralApproachTarget_RemovesItsUnstartedPermission()
        {
            GameEntity attacker = CreateMob(10u, FIRST_TEAM, float3.zero);
            CreateMob(20u, FIRST_TEAM, new float3(PAIR_DISTANCE, 0f, 0f));
            attacker.AddMobTarget(TARGET_ID, float3.zero, TICK, false);
            UpdatePack();
            Assert.That(attacker.hasPackAttackPermission, Is.True);
            Assert.That(attacker.packAttackPermission.HasStarted, Is.False);
            _relations.Set(attacker.networkId.Value, TARGET_ID, MobFactionRelation.Neutral);

            _permissions.Execute();

            Assert.That(attacker.hasPackAttackPermission, Is.False);
            Assert.That(attacker.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.None));
        }

        [Test]
        public void TargetBecomingNeutral_PreservesARunningAttackUntilItFinishes()
        {
            GameEntity attacker = CreateMob(10u, FIRST_TEAM, float3.zero);
            CreateMob(20u, FIRST_TEAM, new float3(PAIR_DISTANCE, 0f, 0f));
            attacker.AddMobTarget(TARGET_ID, float3.zero, TICK, false);
            UpdatePack();
            Assert.That(attacker.hasPackAttackPermission, Is.True);
            attacker.ReplaceCombatActionState(new CombatActionState { ActionId = (ushort)CombatActionId.CreatureAttack });
            _permissions.Cleanup();
            Assert.That(attacker.packAttackPermission.HasStarted, Is.True);
            _relations.Set(attacker.networkId.Value, TARGET_ID, MobFactionRelation.Neutral);
            _contexts.game.ReplaceSimulationTick((int)TICK + _species.AttackTurnTicks + 1);

            _permissions.Execute();

            Assert.That(attacker.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.CreatureAttack));
            Assert.That(attacker.hasPackAttackPermission, Is.True);
            Assert.That(attacker.packAttackPermission.HasStarted, Is.True);
            Assert.That(attacker.packAttackPermission.TargetNetworkId, Is.EqualTo(TARGET_ID));
            Assert.That(attacker.packAttackPermission.GrantedAtTick, Is.EqualTo(TICK));
            attacker.ReplaceCombatActionState(_combatActionStateMachine.Idle);

            _permissions.Execute();

            Assert.That(attacker.hasPackAttackPermission, Is.False);
        }

        private Contexts CreateContexts()
        {
            Contexts contexts = new Contexts();
            contexts.game.SetSimulationTick((int)TICK);
            contexts.game.SetNextNetworkId(FIRST_PACK_ID);
            GameEntity target = contexts.game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.isPlayer = true;
            target.AddPosition(float3.zero);
            target.AddHealth(HEALTH, HEALTH);
            target.AddTeamId(TARGET_TEAM);

            return contexts;
        }

        private GameEntity CreateMob(uint id, byte team, float3 position)
        {
            return CreateMob(_contexts, id, team, position);
        }

        private GameEntity CreateMob(Contexts contexts, uint id, byte team, float3 position)
        {
            GameEntity mob = contexts.game.CreateEntity();
            mob.AddNetworkId(id);
            mob.isMob = true;
            mob.AddMobSpeciesId(SPECIES_ID);
            mob.AddMobFaction(MobFaction.Creatures, 0UL, PLAYERS_BIT);
            mob.AddMobPackId(MobSpawn.NO_PACK);
            mob.AddPosition(position);
            mob.AddRotation(quaternion.identity);
            mob.AddCapsuleShape(_species.Radius, _species.Height);
            mob.AddHealth(HEALTH, HEALTH);
            mob.AddTeamId(team);
            mob.AddMobBehaviourState(_behaviour.IndexOfKey(MobBehaviourDefaults.CHASE), TICK, TICK);
            mob.AddCombatActionState(_combatActionStateMachine.Idle);
            mob.isCanPerformCombatActions = true;
            mob.isCanPerformLandOnlyActions = true;

            return mob;
        }

        private void UpdatePack()
        {
            _membership.Execute();
            _alerts.Execute();
            _permissions.Execute();
            _permissions.Cleanup();
            _membership.Cleanup();
        }

        private void SetNeutralChain(DirectedRelations relations)
        {
            relations.SetMutual(10u, 20u, MobFactionRelation.Neutral);
            relations.SetMutual(20u, 30u, MobFactionRelation.Neutral);
            relations.SetMutual(10u, 30u, MobFactionRelation.Hostile);
        }

        private uint[] RecordMembership(bool reverse)
        {
            Contexts contexts = CreateContexts();

            try
            {
                uint[] ids = { 10u, 20u, 30u };
                byte[] teams = { FIRST_TEAM, SECOND_TEAM, THIRD_TEAM };

                for (int created = 0; created < ids.Length; created++)
                {
                    int index = reverse ? ids.Length - created - 1 : created;
                    CreateMob(contexts, ids[index], teams[index], new float3(index * NEIGHBOR_DISTANCE, 0f, 0f));
                }

                DirectedRelations relations = new DirectedRelations();
                SetNeutralChain(relations);
                PackEntityFactory packs = new PackEntityFactory(contexts, new NetworkIdAllocator(contexts));
                AssignMobPacksSystem membership = new AssignMobPacksSystem(contexts, _settings, packs, relations, packGroupRulesDependency: _testComposition.Get<PackGroupRules>());
                membership.Execute();
                uint[] assignment = new uint[ids.Length];

                for (int index = 0; index < ids.Length; index++)
                    assignment[index] = contexts.game.GetEntityWithNetworkId(ids[index]).mobPackId.Value;

                Assert.That(assignment[0], Is.Not.EqualTo(MobSpawn.NO_PACK));
                Assert.That(assignment[1], Is.EqualTo(assignment[0]));
                Assert.That(assignment[2], Is.EqualTo(MobSpawn.NO_PACK));

                return assignment;
            }
            finally
            {
                contexts.game.DestroyAllEntities();
                contexts.game.Reset();
            }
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

        private sealed class DirectedRelations : IPackGroupRelations
        {
            private readonly Dictionary<ulong, MobFactionRelation> _values = new Dictionary<ulong, MobFactionRelation>();
            private readonly MobFactionRules _mobFactionRules;
            private readonly AuthoringComposition _testComposition = new AuthoringComposition();
            public DirectedRelations()
            {
                _mobFactionRules = _testComposition.Get<MobFactionRules>();
            }

            public MobFactionRelation GetRelation(GameEntity source, GameEntity target)
            {
                ulong key = KeyOf(source.networkId.Value, target.networkId.Value);

                if (_values.TryGetValue(key, out MobFactionRelation relation))
                    return relation;

                return _mobFactionRules.GetRelation(source, target);
            }

            public void Set(uint source, uint target, MobFactionRelation relation)
            {
                _values[KeyOf(source, target)] = relation;
            }

            public void SetMutual(uint first, uint second, MobFactionRelation relation)
            {
                Set(first, second, relation);
                Set(second, first, relation);
            }

            private ulong KeyOf(uint source, uint target)
            {
                return ((ulong)source << 32) | target;
            }
        }
    }
}
