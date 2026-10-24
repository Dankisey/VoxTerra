using System.Collections.Generic;
using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Gameplay.Features.Pack.Systems;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class CampPackTests
    {
        private const uint TICK = 1000u;
        private const uint FIRST_PACK_ID = 2000u;
        private const uint TARGET_ID = 500u;
        private const ushort GOBLIN_ID = 1;
        private const ushort TROLL_ID = 2;
        private const int GANG_BUDGET = 3;
        private const int TROLL_COST = 2;
        private const float HEALTH = 60f;
        private const float NEAR = 2f;
        private const float OUT_OF_APPROACH = 10f;
        private const ulong HOSTILE_PLAYERS = 1UL << (int)MobFaction.Players;

        private readonly List<Object> _objects = new List<Object>();
        private Contexts _contexts;
        private MobBehaviourDefinition _behaviour;
        private MobSpeciesDefinition _goblin;
        private MobSpeciesDefinition _troll;
        private MobSettings _settings;
        private PackEntityFactory _packs;
        private AssignMobPacksSystem _membership;
        private RegisterPackTargetsSystem _alerts;
        private AssignPackAttackPermissionsSystem _permissions;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly MobBehaviourDefaults _mobBehaviourDefaults;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CampPackTests()
        {
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _mobBehaviourDefaults = _testComposition.Get<MobBehaviourDefaults>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick((int)TICK);
            _contexts.game.SetNextNetworkId(FIRST_PACK_ID);
            _behaviour = Keep(_mobBehaviourDefaults.CreateWolf(null));
            _goblin = CreateSpecies(GOBLIN_ID);
            _troll = CreateSpecies(TROLL_ID).WithPackTurnCost(TROLL_COST).WithPackAttackLimit(1);
            _troll.ApplyBodyForAuthoring(1.45f, 3.9375f);
            _settings = Keep(ScriptableObject.CreateInstance<MobSettings>());
            _settings.AddSpeciesForAuthoring(_goblin);
            _settings.AddSpeciesForAuthoring(_troll);
            MobBrain brain = new MobBrain();
            _packs = new PackEntityFactory(_contexts, new NetworkIdAllocator(_contexts));
            _membership = new AssignMobPacksSystem(_contexts, _settings, _packs, new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>()),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>());
            _alerts = new RegisterPackTargetsSystem(_contexts, _settings, brain, new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>()),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>(),
                teamRelationDependency: _testComposition.Get<TeamRelation>());
            _permissions = new AssignPackAttackPermissionsSystem(_contexts, _settings, brain, new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>()),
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
        public void CampMembers_KeepTheirGroupFarApart_AndWanderersNeverJoinIt()
        {
            uint campId = _packs.CreateFixed(GANG_BUDGET).packId.Value;
            GameEntity first = CreateMob(10u, _goblin, float3.zero, campId);
            GameEntity second = CreateMob(20u, _goblin, new float3(60f, 0f, 0f), campId);
            GameEntity wanderer = CreateMob(30u, _goblin, new float3(1f, 0f, 0f), MobSpawn.NO_PACK);
            GameEntity otherWanderer = CreateMob(40u, _goblin, new float3(2f, 0f, 0f), MobSpawn.NO_PACK);

            UpdateMembership();

            Assert.That(first.mobPackId.Value, Is.EqualTo(campId));
            Assert.That(second.mobPackId.Value, Is.EqualTo(campId), "The closed group stays together beyond 24 m");
            Assert.That(wanderer.mobPackId.Value, Is.Not.EqualTo(campId));
            Assert.That(otherWanderer.mobPackId.Value, Is.EqualTo(wanderer.mobPackId.Value), "Wanderers group with each other");
            Assert.That(wanderer.mobPackId.Value, Is.Not.EqualTo(MobSpawn.NO_PACK));
        }

        [Test]
        public void CampGroup_SharesTheEnemyAcrossAnyDistance_EvenWithDifferentBodies()
        {
            uint campId = _packs.CreateFixed(GANG_BUDGET).packId.Value;
            GameEntity watcher = CreateMob(10u, _goblin, new float3(0f, 0f, NEAR), campId);
            CreateMob(20u, _troll, new float3(40f, 0f, 0f), campId, isLeader: true);
            watcher.AddMobSight(TARGET_ID, float3.zero);

            UpdateMembership();

            GameEntity pack = _contexts.game.GetEntityWithPackId(campId);
            Assert.That(pack.hasPackTarget, Is.True);
            Assert.That(pack.packTarget.NetworkId, Is.EqualTo(TARGET_ID));
        }

        [Test]
        public void LeaderOfCostTwo_LeavesRoomForOneMemberInABudgetOfThree()
        {
            uint campId = _packs.CreateFixed(GANG_BUDGET).packId.Value;
            GameEntity troll = HuntingMob(10u, _troll, NEAR, campId, isLeader: true);
            List<GameEntity> goblins = new List<GameEntity>
            {
                HuntingMob(20u, _goblin, NEAR, campId),
                HuntingMob(30u, _goblin, NEAR, campId),
                HuntingMob(40u, _goblin, NEAR, campId)
            };

            UpdateMembership();

            Assert.That(troll.hasPackAttackPermission, Is.True);
            Assert.That(PermissionCount(goblins), Is.EqualTo(GANG_BUDGET - TROLL_COST));
        }

        [Test]
        public void Leader_TakesOverWaitingTurns_ButLetsAStartedAttackFinish()
        {
            uint campId = _packs.CreateFixed(GANG_BUDGET).packId.Value;
            GameEntity troll = HuntingMob(10u, _troll, OUT_OF_APPROACH, campId, isLeader: true);
            GameEntity striking = HuntingMob(20u, _goblin, NEAR, campId);
            GameEntity firstWaiting = HuntingMob(30u, _goblin, NEAR, campId);
            GameEntity secondWaiting = HuntingMob(40u, _goblin, NEAR, campId);
            UpdateMembership();
            Assert.That(PermissionCount(new List<GameEntity> { striking, firstWaiting, secondWaiting }), Is.EqualTo(GANG_BUDGET));
            StartAttack(striking);
            NextTick(1);
            troll.ReplacePosition(new float3(0f, 0f, NEAR));

            UpdateMembership();

            Assert.That(troll.hasPackAttackPermission, Is.True, "The leader does not wait for attacks that have not started");
            Assert.That(striking.hasPackAttackPermission, Is.True, "A started attack finishes");
            Assert.That(firstWaiting.hasPackAttackPermission || secondWaiting.hasPackAttackPermission, Is.False);
        }

        [Test]
        public void WaitingLeader_GetsTheNextFreePlaceBeforeOthers()
        {
            uint campId = _packs.CreateFixed(GANG_BUDGET).packId.Value;
            GameEntity troll = HuntingMob(10u, _troll, OUT_OF_APPROACH, campId, isLeader: true);
            GameEntity first = HuntingMob(20u, _goblin, NEAR, campId);
            GameEntity second = HuntingMob(30u, _goblin, NEAR, campId);
            GameEntity third = HuntingMob(40u, _goblin, OUT_OF_APPROACH, campId);
            UpdateMembership();
            StartAttack(first);
            StartAttack(second);
            NextTick(1);
            UpdateMembership();
            troll.ReplacePosition(new float3(0f, 0f, NEAR));
            third.ReplacePosition(new float3(0f, 0f, NEAR));
            NextTick(2);

            UpdateMembership();

            Assert.That(troll.hasPackAttackPermission, Is.False, "Two started attacks occupy two of three slots");
            Assert.That(third.hasPackAttackPermission, Is.False, "No new slots while the leader waits");
            first.ReplaceCombatActionState(_combatActionStateMachine.Idle);
            NextTick(3);

            UpdateMembership();

            Assert.That(troll.hasPackAttackPermission, Is.True);
            Assert.That(third.hasPackAttackPermission, Is.False);
        }

        [Test]
        public void TurnDearerThanTheLimit_IsGivenWhenNobodyHoldsOne()
        {
            GameEntity troll = HuntingMob(10u, _troll, NEAR, MobSpawn.NO_PACK);
            GameEntity goblin = HuntingMob(20u, _goblin, NEAR, MobSpawn.NO_PACK);
            UpdateMembership();
            Assert.That(goblin.mobPackId.Value, Is.EqualTo(troll.mobPackId.Value), "Wanderers with different bodies share a pack");
            Assert.That(troll.hasPackAttackPermission || goblin.hasPackAttackPermission, Is.True);
            bool trollWasServed = troll.hasPackAttackPermission;

            for (int round = 1; round <= 3 && trollWasServed == false; round++)
            {
                if (goblin.hasPackAttackPermission)
                    StartAttack(goblin);

                NextTick(round * 2 - 1);
                UpdateMembership();
                goblin.ReplaceCombatActionState(_combatActionStateMachine.Idle);
                NextTick(round * 2);
                UpdateMembership();
                trollWasServed = troll.hasPackAttackPermission;
            }

            Assert.That(trollWasServed, Is.True, "Pack limit 1 must not permanently block a troll costing 2");
            Assert.That(goblin.hasPackAttackPermission, Is.False);
        }

        private MobSpeciesDefinition CreateSpecies(ushort id)
        {
            MobSpeciesDefinition species = Keep(_mobSpeciesDefinitionCreator.Create(id, null));
            species.ApplyBehaviourForAuthoring(_behaviour);

            return species;
        }

        private GameEntity CreateMob(uint id, MobSpeciesDefinition species, float3 position, uint packId, bool isLeader = false)
        {
            GameEntity mob = _contexts.game.CreateEntity();
            mob.AddNetworkId(id);
            mob.isMob = true;
            mob.isPackLeader = isLeader;
            mob.AddMobPackId(packId);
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

        private GameEntity HuntingMob(uint id, MobSpeciesDefinition species, float distance, uint packId, bool isLeader = false)
        {
            GameEntity mob = CreateMob(id, species, new float3(0f, 0f, distance), packId, isLeader);
            mob.AddMobTarget(TARGET_ID, float3.zero, TICK, false);

            return mob;
        }

        private void StartAttack(GameEntity mob)
        {
            mob.ReplaceCombatActionState(new CombatActionState { ActionId = (ushort)CombatActionId.CreatureAttack });
        }

        private void NextTick(int step)
        {
            _contexts.game.ReplaceSimulationTick((int)TICK + step);
        }

        private void UpdateMembership()
        {
            _membership.Execute();
            _alerts.Execute();
            _permissions.Execute();
            _permissions.Cleanup();
            _membership.Cleanup();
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

        private T Keep<T>(T value) where T : Object
        {
            _objects.Add(value);

            return value;
        }
    }
}
