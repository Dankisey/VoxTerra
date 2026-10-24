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
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;

namespace _Project.Code.Tests.AI
{
    public sealed class PackSystemsTests
    {
        private const uint PACK_ID = 500u;
        private const uint TARGET_ID = 100u;
        private const uint FIRST_TICK = 1000u;
        private const ushort SPECIES_ID = 1;
        private const int MOB_COUNT = 12;
        private const int ATTACK_LIMIT = 3;
        private const ulong HOSTILE_PLAYERS = 1UL << (int)MobFaction.Players;

        private Contexts _contexts;
        private MobBehaviourDefinition _behaviour;
        private MobSpeciesDefinition _species;
        private MobSettings _settings;
        private AssignPackAttackPermissionsSystem _assign;
        private RegisterPackTargetsSystem _alerts;
        private AssignMobPacksSystem _membership;
        private GameEntity _pack;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly MobBehaviourDefaults _mobBehaviourDefaults;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PackSystemsTests()
        {
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _mobBehaviourDefaults = _testComposition.Get<MobBehaviourDefaults>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick((int)FIRST_TICK);
            _behaviour = _mobBehaviourDefaults.CreateWolf(null);
            _species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, null).WithPackAttackLimit(ATTACK_LIMIT);
            _species.ApplyBehaviourForAuthoring(_behaviour);
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_species);
            _assign = new AssignPackAttackPermissionsSystem(_contexts, _settings, new MobBrain(), new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>()),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>());
            _alerts = new RegisterPackTargetsSystem(_contexts, _settings, new MobBrain(), new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>()),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>(),
                teamRelationDependency: _testComposition.Get<TeamRelation>());
            PackEntityFactory packs = new PackEntityFactory(_contexts, new NetworkIdAllocator(_contexts));
            _membership = new AssignMobPacksSystem(_contexts, _settings, packs, new FactionPackGroupRelations(mobFactionRulesDependency: _testComposition.Get<MobFactionRules>()),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>());
            _pack = _contexts.game.CreateEntity();
            _pack.AddPackId(PACK_ID);
            GameEntity target = _contexts.game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.isPlayer = true;
            target.AddPosition(float3.zero);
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
        public void TwelveAggressiveMembers_GetOnlyTheConfiguredNumberOfTurns()
        {
            List<GameEntity> mobs = CreateMobs(false);

            _assign.Execute();

            Assert.That(PermittedIds(mobs), Is.EqualTo(new uint[] { 1u, 2u, 3u }));
        }

        [Test]
        public void ReverseCreationOrder_GivesTheSameTurns()
        {
            List<GameEntity> mobs = CreateMobs(true);

            _assign.Execute();

            Assert.That(PermittedIds(mobs), Is.EqualTo(new uint[] { 1u, 2u, 3u }));
        }

        [Test]
        public void FinishedAttacks_PassTurnsToEveryMemberBeforeRepeating()
        {
            List<GameEntity> mobs = CreateMobs(false);
            HashSet<uint> served = new HashSet<uint>();

            for (int round = 0; round < MOB_COUNT / ATTACK_LIMIT; round++)
            {
                _assign.Execute();

                foreach (GameEntity mob in mobs)
                {
                    if (mob.hasPackAttackPermission == false)
                        continue;

                    Assert.That(served.Add(mob.networkId.Value), Is.True, "Repeated before a full round");
                    mob.ReplaceCombatActionState(new CombatActionState { ActionId = (ushort)CombatActionId.CreatureAttack });
                }

                _assign.Cleanup();

                foreach (GameEntity mob in mobs)
                    mob.ReplaceCombatActionState(_combatActionStateMachine.Idle);

                _contexts.game.ReplaceSimulationTick((int)FIRST_TICK + round + 1);
            }

            Assert.That(served.Count, Is.EqualTo(MOB_COUNT));
        }

        [Test]
        public void RunningAttacks_KeepTheirTurnPastTheApproachDeadline()
        {
            List<GameEntity> mobs = CreateMobs(false);
            _assign.Execute();

            for (int index = 0; index < ATTACK_LIMIT; index++)
                mobs[index].ReplaceCombatActionState(new CombatActionState { ActionId = (ushort)CombatActionId.CreatureAttack });

            _contexts.game.ReplaceSimulationTick((int)(FIRST_TICK + (uint)_species.AttackTurnTicks + 1u));
            _assign.Execute();

            Assert.That(PermittedIds(mobs), Is.EqualTo(new uint[] { 1u, 2u, 3u }));
        }

        [Test]
        public void MissedApproachDeadline_PassesTurnsToTheNextMembers()
        {
            List<GameEntity> mobs = CreateMobs(false);
            _assign.Execute();
            _contexts.game.ReplaceSimulationTick((int)(FIRST_TICK + (uint)_species.AttackTurnTicks));

            _assign.Execute();

            Assert.That(PermittedIds(mobs), Is.EqualTo(new uint[] { 4u, 5u, 6u }));
        }

        [Test]
        public void DeadMember_ReleasesItsTurnImmediately()
        {
            List<GameEntity> mobs = CreateMobs(false);
            _assign.Execute();
            mobs[0].isDead = true;

            _assign.Execute();

            Assert.That(PermittedIds(mobs), Is.EqualTo(new uint[] { 2u, 3u, 4u }));
        }

        [Test]
        public void StaleSavedSight_DoesNotRenewThePackAlert()
        {
            GameEntity mob = CreateMob(1u);
            mob.ReplaceMobBehaviourState(0, FIRST_TICK, FIRST_TICK);
            mob.AddMobSight(TARGET_ID, new float3(0f, 0f, 2f));
            _alerts.Execute();
            mob.ReplaceMobBehaviourState(0, FIRST_TICK, FIRST_TICK + 10u);
            _contexts.game.ReplaceSimulationTick((int)FIRST_TICK + 1);

            _alerts.Execute();

            Assert.That(_pack.packTarget.SeenAtTick, Is.EqualTo(FIRST_TICK));
        }

        [Test]
        public void EmptyPack_AndItsCommonQueueAreRemovedByTheMembershipPipeline()
        {
            GameEntity mob = CreateMob(1u);
            _assign.Execute();
            Assert.That(_contexts.game.GetGroup(GameMatcher.PackAttackCursor).count, Is.EqualTo(1));
            mob.isDead = true;

            _membership.Execute();
            _alerts.Execute();
            _assign.Execute();
            _assign.Cleanup();
            _membership.Cleanup();

            Assert.That(_contexts.game.GetEntityWithPackId(PACK_ID), Is.Null);
            Assert.That(_contexts.game.GetGroup(GameMatcher.PackAttackCursor).count, Is.Zero);
        }

        private List<GameEntity> CreateMobs(bool reverse)
        {
            List<GameEntity> mobs = new List<GameEntity>();

            for (int index = 0; index < MOB_COUNT; index++)
            {
                uint id = (uint)(reverse ? MOB_COUNT - index : index + 1);
                mobs.Add(CreateMob(id));
            }

            mobs.Sort((left, right) => left.networkId.Value.CompareTo(right.networkId.Value));

            return mobs;
        }

        private GameEntity CreateMob(uint id)
        {
            GameEntity mob = _contexts.game.CreateEntity();
            mob.AddNetworkId(id);
            mob.isMob = true;
            mob.AddMobPackId(PACK_ID);
            mob.AddMobSpeciesId(SPECIES_ID);
            mob.AddMobFaction(MobFaction.Creatures, 0UL, HOSTILE_PLAYERS);
            mob.AddPosition(new float3(0f, 0f, 1f));
            mob.AddTeamId(CombatTeams.CREATURES);
            mob.AddMobBehaviourState(_behaviour.IndexOfKey(MobBehaviourDefaults.CHASE), FIRST_TICK, FIRST_TICK);
            mob.AddMobTarget(TARGET_ID, float3.zero, FIRST_TICK, false);
            mob.AddCombatActionState(_combatActionStateMachine.Idle);
            mob.isCanPerformCombatActions = true;

            return mob;
        }

        private List<uint> PermittedIds(List<GameEntity> mobs)
        {
            List<uint> ids = new List<uint>();

            foreach (GameEntity mob in mobs)
            {
                if (mob.hasPackAttackPermission)
                    ids.Add(mob.networkId.Value);
            }

            return ids;
        }
    }

    public sealed class PackFightTests
    {
        private const int SEED = 741;
        private const int MOB_COUNT = 12;
        private const int FIGHT_TICKS = 600;
        private const int ATTACK_LIMIT = 3;

        [Test]
        public void TwelveWolves_RespectTheLimitAndTakeTurnsInARealTick()
        {
            using (MobTestScene scene = new MobTestScene(SEED))
            {
                List<GameEntity> wolves = SpawnFight(scene);
                HashSet<uint> attackingIds = new HashSet<uint>();
                int highestAttackingCount = 0;

                for (int tick = 0; tick < FIGHT_TICKS; tick++)
                {
                    scene.RunTicks(1);
                    int attackingCount = 0;

                    foreach (GameEntity wolf in wolves)
                    {
                        bool isAttacking = wolf.combatActionState.Value.ActionId == (ushort)CombatActionId.CreatureAttack;

                        if (isAttacking)
                        {
                            attackingCount++;
                            attackingIds.Add(wolf.networkId.Value);
                        }
                    }

                    highestAttackingCount = math.max(highestAttackingCount, attackingCount);
                    Assert.That(attackingCount, Is.LessThanOrEqualTo(ATTACK_LIMIT), "tick " + scene.Tick);
                }

                Assert.That(highestAttackingCount, Is.GreaterThan(0));
                Assert.That(attackingIds.Count, Is.EqualTo(MOB_COUNT), "Every member must get its attack turn");
            }
        }

        [Test]
        public void TwoHundredTickPackFights_WithTheSameSeedMatchBitForBit()
        {
            Assert.That(RecordFight(), Is.EqualTo(RecordFight()));
        }

        private List<GameEntity> SpawnFight(MobTestScene scene)
        {
            GameEntity pack = scene.CreatePack();
            scene.SpawnDurablePlayer(new float3(0f, MobTestScene.GROUND, 0f));
            List<GameEntity> wolves = new List<GameEntity>();

            for (int index = 0; index < MOB_COUNT; index++)
            {
                float3 feet = new float3(-3f + (index % 4) * 2f, MobTestScene.GROUND, -4f - (index / 4) * 2f);
                float yaw = math.atan2(-feet.x, -feet.z);
                wolves.Add(scene.SpawnPackWolf(feet, yaw, pack.packId.Value));
            }

            return wolves;
        }

        private List<uint> RecordFight()
        {
            using (MobTestScene scene = new MobTestScene(SEED))
            {
                List<GameEntity> wolves = SpawnFight(scene);
                List<uint> record = new List<uint>();
                HashSet<uint> previousOwners = new HashSet<uint>();
                HashSet<uint> currentOwners = new HashSet<uint>();
                List<GameEntity> queueBuffer = new List<GameEntity>();
                Entitas.IGroup<GameEntity> queues = scene.World.Game.GetGroup(GameMatcher.PackAttackCursor);
                bool hasAttacked = false;
                bool hasChangedTurn = false;
                uint firstReleasedOwner = 0u;

                for (int tick = 0; tick < 200; tick++)
                {
                    scene.RunTicks(1);
                    currentOwners.Clear();

                    foreach (GameEntity wolf in wolves)
                    {
                        bool hasPermission = wolf.hasPackAttackPermission;
                        bool heldBefore = previousOwners.Contains(wolf.networkId.Value);
                        hasAttacked |= wolf.combatActionState.Value.ActionId == (ushort)CombatActionId.CreatureAttack;
                        bool capturesFirstRelease = heldBefore && hasPermission == false && firstReleasedOwner == 0u;

                        if (capturesFirstRelease)
                            firstReleasedOwner = wolf.networkId.Value;

                        if (hasPermission)
                            currentOwners.Add(wolf.networkId.Value);

                        uint3 position = math.asuint(wolf.position.Value);
                        record.Add(position.x);
                        record.Add(position.y);
                        record.Add(position.z);
                        record.Add((uint)wolf.mobBehaviourState.StateIndex);
                        record.Add(wolf.combatActionState.Value.ActionInstanceId);
                        record.Add(wolf.combatActionState.Value.ActionId);
                        record.Add(hasPermission ? 1u : 0u);
                        record.Add(hasPermission ? wolf.packAttackPermission.TargetNetworkId : 0u);
                        record.Add(hasPermission ? wolf.packAttackPermission.GrantedAtTick : 0u);
                        record.Add(hasPermission && wolf.packAttackPermission.HasStarted ? 1u : 0u);
                    }

                    foreach (uint owner in currentOwners)
                    {
                        bool isNewOwner = previousOwners.Contains(owner) == false;
                        bool followsReleasedOwner = firstReleasedOwner != 0u && owner != firstReleasedOwner && isNewOwner;
                        hasChangedTurn |= followsReleasedOwner;
                    }

                    HashSet<uint> oldOwners = previousOwners;
                    previousOwners = currentOwners;
                    currentOwners = oldOwners;
                    queues.GetEntities(queueBuffer).Sort((left, right) => left.packAttackCursor.PackId.CompareTo(right.packAttackCursor.PackId));
                    record.Add((uint)queueBuffer.Count);

                    foreach (GameEntity queue in queueBuffer)
                    {
                        record.Add(queue.packAttackCursor.PackId);
                        record.Add(queue.packAttackCursor.Value);
                    }
                }

                Assert.That(hasAttacked, Is.True, "The run must include attacks");
                Assert.That(hasChangedTurn, Is.True, "The run must pass the freed slot to another member");

                return record;
            }
        }
    }
}
