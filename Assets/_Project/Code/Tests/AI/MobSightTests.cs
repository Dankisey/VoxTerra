using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using _Project.Code.Tests.Movement;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.AI
{
    /// <remarks>Настоящий мир и Sense → Decide, без движения: расстояние и укрытие меняет только сценарий.</remarks>
    [TestFixture]
    public sealed class MobSightTests
    {
        private const ushort SPECIES_ID = 1;
        private const uint START_TICK = 100u;
        private const uint DECISION_STEP = 10u;
        private const float CELL_CENTER = 0.5f;
        private const float NEAR_DISTANCE = 6f;
        private const float FAR_DISTANCE = 40f;
        private const float BEHIND_DISTANCE = 24f;
        private const float PLAYER_RADIUS = 0.4f;
        private const float PLAYER_HEIGHT = 1.9375f;
        private const float PLAYER_HEALTH = 100f;
        private const byte PLAYER_TEAM = 0;
        private const int WALL_Z = 20;
        private const int WALL_HALF_WIDTH = 3;
        private const int WALL_HEIGHT = 3;
        private const float EYE_SHARE = 0.8f;
        private const float HEAD_SHARE = 0.9f;
        private const float CHEST_SHARE = 0.6f;
        private const float FEET_SHARE = 0.15f;

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobBehaviourDefinition _behaviour;
        private MobSpeciesDefinition _species;
        private MobSettings _settings;
        private NetworkIdAllocator _networkIds;
        private MobEntityFactory _mobs;
        private Systems _systems;

        public enum TargetRule
        {
            Invisible,
            Ally,
            Dead,
            Ignored,
            ReturningHome
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _world.AddAirLayerAbove();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateBaseline());
            _behaviour = MobBehaviourDefaults.CreateWolf(MobBehaviourDefaults.FindReturnHomeShield(_catalog.Definitions));
            _species = MobSpeciesDefinition.Create(SPECIES_ID, FindBite());
            _species.ApplyBehaviourForAuthoring(_behaviour);
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_species);
            _networkIds = new NetworkIdAllocator(_world.Contexts);
            _mobs = new MobEntityFactory(_world.Contexts, _networkIds, _catalog, _settings);
            MobBrain brain = new MobBrain();
            _systems = new Systems()
                .Add(new ResolveCharacterCapabilitiesSystem(_world.Contexts, _catalog))
                .Add(new SenseMobTargetsSystem(_world.Contexts, _world, _settings, brain, _catalog))
                .Add(new DecideMobBehaviourSystem(_world.Contexts, _settings, brain, new WorldSeed()));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _world.Dispose();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_behaviour);
            Object.DestroyImmediate(_catalog);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UnknownEnemyBeyondSightDistance_IsNotDiscovered(bool isAbove)
        {
            GameEntity wolf = CreateWolf();
            float3 offset = isAbove ? new float3(0f, FAR_DISTANCE, 0f) : new float3(0f, 0f, FAR_DISTANCE);
            GameEntity player = CreatePlayer(wolf.position.Value + offset);
            Assert.That(HasBlockedRay(wolf, player, CHEST_SHARE), Is.False, "отказ должен быть от дальности, а не от неизвестного мира");

            Tick(START_TICK);

            Assert.That(wolf.hasMobSight, Is.False);
            Assert.That(wolf.hasMobTarget, Is.False, "дальняя открытая цель ещё неизвестна");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KnownEnemyMovesBeyondSightDistance_OpenRayKeepsSightAndRenewsMemory(bool isAbove)
        {
            GameEntity wolf = CreateWolf();
            GameEntity player = AcquireEnemy(wolf);
            float3 offset = isAbove ? new float3(0f, FAR_DISTANCE, 0f) : new float3(0f, 0f, FAR_DISTANCE);
            player.ReplacePosition(wolf.position.Value + offset);
            Assert.That(math.distance(wolf.position.Value, player.position.Value), Is.GreaterThan(_behaviour.SightDistance));
            Assert.That(HasBlockedRay(wolf, player, CHEST_SHARE), Is.False);
            uint observedThrough = START_TICK + (uint)_behaviour.ForgetTargetAfterTicks + DECISION_STEP;

            for (uint tick = START_TICK + DECISION_STEP; tick <= observedThrough; tick += DECISION_STEP)
            {
                Tick(tick);
                AssertSees(wolf, player);
                Assert.That(wolf.mobTarget.LastSeenTick, Is.EqualTo(tick), "открытый луч продлевает память на каждом решении");
            }

            Assert.That(wolf.mobTarget.LastSeenTick, Is.GreaterThan(START_TICK + (uint)_behaviour.ForgetTargetAfterTicks));
        }

        [Test]
        public void KnownEnemyMovesBehindTheObserver_OpenRayKeepsSightOutsideTheCone()
        {
            GameEntity wolf = CreateWolf();
            GameEntity player = AcquireEnemy(wolf);
            player.ReplacePosition(wolf.position.Value - new float3(0f, 0f, NEAR_DISTANCE));
            float3 forward = math.mul(wolf.rotation.Value, math.forward());
            Assert.That(math.dot(forward, player.position.Value - wolf.position.Value), Is.LessThan(0f), "враг действительно сзади");

            Tick(START_TICK + DECISION_STEP);

            AssertSees(wolf, player);
        }

        [Test]
        public void KnownTargetWithoutAnEarlierSight_IsSeenOutsideDistanceAndCone()
        {
            GameEntity wolf = CreateWolf();
            GameEntity player = CreatePlayer(wolf.position.Value - new float3(0f, 0f, BEHIND_DISTANCE));
            Assert.That(HasBlockedRay(wolf, player, CHEST_SHARE), Is.False);
            Tick(START_TICK);
            Assert.That(wolf.hasMobSight, Is.False, "дальний враг сзади не обнаружен личным зрением");
            Assert.That(wolf.hasMobTarget, Is.False);
            // Удар и оповещение стаи передают ту же память; личного обнаружения ещё не было.
            wolf.AddMobTarget(player.networkId.Value, player.position.Value, START_TICK, false);

            Tick(START_TICK + DECISION_STEP);

            AssertSees(wolf, player);
            Assert.That(wolf.mobTarget.LastSeenTick, Is.EqualTo(START_TICK + DECISION_STEP));
        }

        [Test]
        public void KnownFarEnemy_WithOnlyFeetVisibleUnderABeam_IsStillSeen()
        {
            GameEntity wolf = CreateWolf();
            GameEntity player = AcquireEnemy(wolf);
            player.ReplacePosition(wolf.position.Value + new float3(0f, 0f, FAR_DISTANCE));
            int beamY = (int)MovementTestWorld.GROUND_HEIGHT + 1;
            _world.PlaceBlocksInBox(new int3(-WALL_HALF_WIDTH, beamY, WALL_Z), new int3(WALL_HALF_WIDTH, beamY, WALL_Z), BlockType.Stone);
            Assert.That(HasBlockedRay(wolf, player, HEAD_SHARE), Is.True, "балка закрывает голову");
            Assert.That(HasBlockedRay(wolf, player, CHEST_SHARE), Is.True, "балка закрывает грудь");
            Assert.That(HasBlockedRay(wolf, player, FEET_SHARE), Is.False, "ноги открыты — не все лучи перекрыты");

            Tick(START_TICK + DECISION_STEP);

            AssertSees(wolf, player);
        }

        [Test]
        public void KnownFarEnemy_BehindAFullWallIsLostAndForgotten_ThenNeedsInitialDetectionAgain()
        {
            GameEntity wolf = CreateWolf();
            GameEntity player = AcquireEnemy(wolf);
            player.ReplacePosition(wolf.position.Value + new float3(0f, 0f, FAR_DISTANCE));
            uint lastSeenTick = START_TICK + DECISION_STEP;
            Tick(lastSeenTick);
            AssertSees(wolf, player);
            PlaceFullWall(BlockType.Stone);
            Assert.That(HasBlockedRay(wolf, player, HEAD_SHARE), Is.True);
            Assert.That(HasBlockedRay(wolf, player, CHEST_SHARE), Is.True);
            Assert.That(HasBlockedRay(wolf, player, FEET_SHARE), Is.True);

            Tick(lastSeenTick + DECISION_STEP);

            Assert.That(wolf.hasMobSight, Is.False);
            Assert.That(wolf.hasMobTarget, Is.True, "укрытие не стирает память сразу");
            Assert.That(wolf.mobTarget.LastSeenTick, Is.EqualTo(lastSeenTick));
            uint forgottenTick = lastSeenTick + (uint)_behaviour.ForgetTargetAfterTicks + DECISION_STEP;
            Tick(forgottenTick);
            Assert.That(wolf.hasMobTarget, Is.False, "за стеной истёк настоящий срок забывания");
            PlaceFullWall(BlockType.Air);
            Assert.That(HasBlockedRay(wolf, player, CHEST_SHARE), Is.False);

            Tick(forgottenTick + DECISION_STEP);

            Assert.That(wolf.hasMobSight, Is.False, "забытый дальний враг вновь требует первого обнаружения");
            Assert.That(wolf.hasMobTarget, Is.False);
        }

        [Test]
        public void KnownFarEnemy_WithoutAnAttack_LosesToANewCloserEnemy()
        {
            GameEntity wolf = CreateWolf();
            GameEntity player = AcquireEnemy(wolf);
            player.ReplacePosition(wolf.position.Value + new float3(0f, 0f, FAR_DISTANCE));
            GameEntity closer = CreatePlayer(wolf.position.Value + new float3(0f, 0f, NEAR_DISTANCE));

            Tick(START_TICK + DECISION_STEP);

            AssertSees(wolf, closer);
        }

        [TestCase(TargetRule.Invisible)]
        [TestCase(TargetRule.Ally)]
        [TestCase(TargetRule.Dead)]
        [TestCase(TargetRule.Ignored)]
        [TestCase(TargetRule.ReturningHome)]
        public void KnownFarEnemy_StillRespectsOtherTargetRules(TargetRule rule)
        {
            GameEntity wolf = CreateWolf();
            GameEntity player = AcquireEnemy(wolf);
            player.ReplacePosition(wolf.position.Value + new float3(0f, 0f, FAR_DISTANCE));
            Tick(START_TICK + DECISION_STEP);
            AssertSees(wolf, player);
            ApplyRule(rule, wolf, player);

            Tick(START_TICK + DECISION_STEP + DECISION_STEP);

            Assert.That(wolf.hasMobSight, Is.False, "удержание не отменяет правило " + rule);
        }

        [TestCase(MobFactionRelation.Neutral)]
        [TestCase(MobFactionRelation.Friendly)]
        public void ChangedToPeacefulRelation_ForgetsKnownTargetAndRejectsAStaleAttack(MobFactionRelation relation)
        {
            GameEntity wolf = CreateWolf();
            GameEntity player = AcquireEnemy(wolf);
            ulong playerBit = MobFactionRules.BitOf(MobFaction.Players);
            ulong friendly = relation == MobFactionRelation.Friendly ? playerBit : 0UL;
            wolf.ReplaceMobFaction(wolf.mobFaction.Value, friendly, 0UL);
            wolf.ReplaceMobBehaviourState(wolf.mobBehaviourState.StateIndex, START_TICK, 0u);

            Tick(START_TICK + DECISION_STEP);

            Assert.That(wolf.hasMobSight, Is.False);
            Assert.That(wolf.hasMobTarget, Is.False);
            wolf.ReplaceMobTarget(player.networkId.Value, player.position.Value, START_TICK, false);
            wolf.ReplaceMobAttackSelfRequest(0f, 0);
            new StartRequestedMobAttacksSystem(_world.Contexts, _settings).Execute();

            Assert.That(wolf.hasMobAttackSelfRequest, Is.False);
            Assert.That(wolf.combatActionState.Value.ActionId, Is.Zero);
        }

        [Test]
        public void HostileWithinFaction_CanNoticeAMobWithTheSameLegacyTeam()
        {
            GameEntity first = CreateWolf();
            GameEntity second = CreateWolf();
            second.ReplacePosition(first.position.Value + new float3(0f, 0f, NEAR_DISTANCE));
            ulong creatureBit = MobFactionRules.BitOf(MobFaction.Creatures);
            first.ReplaceMobFaction(MobFaction.Creatures, 0UL, creatureBit);
            second.ReplaceMobFaction(MobFaction.Creatures, 0UL, creatureBit);

            Tick(START_TICK);

            AssertSees(first, second);
        }

        private GameEntity CreateWolf()
        {
            float3 feet = MovementTestWorld.GroundPosition(CELL_CENTER, CELL_CENTER);

            return _mobs.Create(_species, MobSpawn.At(feet, 0f).WithHome());
        }

        private GameEntity AcquireEnemy(GameEntity wolf)
        {
            GameEntity player = CreatePlayer(wolf.position.Value + new float3(0f, 0f, NEAR_DISTANCE));
            Tick(START_TICK);
            AssertSees(wolf, player);
            Assert.That(wolf.mobTarget.LastSeenTick, Is.EqualTo(START_TICK), "было настоящее первое обнаружение");

            return player;
        }

        private GameEntity CreatePlayer(float3 feet)
        {
            GameEntity entity = _world.Game.CreateEntity();
            entity.AddNetworkId(_networkIds.Allocate());
            entity.isPlayer = true;
            entity.AddPosition(feet);
            entity.AddRotation(quaternion.identity);
            entity.AddCapsuleShape(PLAYER_RADIUS, PLAYER_HEIGHT);
            entity.AddHealth(PLAYER_HEALTH, PLAYER_HEALTH);
            entity.AddTeamId(PLAYER_TEAM);
            entity.AddCombatActionState(CombatActionStateMachine.Idle);
            entity.AddCombatStatuses(default(CombatStatusBuffer));

            return entity;
        }

        private void AssertSees(GameEntity wolf, GameEntity player)
        {
            Assert.That(wolf.hasMobSight, Is.True, "открытый известный враг потерян");
            Assert.That(wolf.mobSight.NetworkId, Is.EqualTo(player.networkId.Value));
            Assert.That(wolf.hasMobTarget, Is.True);
            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
        }

        private bool HasBlockedRay(GameEntity wolf, GameEntity player, float share)
        {
            float3 eye = wolf.position.Value + new float3(0f, wolf.capsuleShape.Height * EYE_SHARE, 0f);
            float3 point = player.position.Value + new float3(0f, player.capsuleShape.Height * share, 0f);
            float3 offset = point - eye;

            return VoxelRaycast.TryFirstSolid(_world, eye, offset, math.length(offset), out _);
        }

        private void PlaceFullWall(BlockType block)
        {
            int floor = (int)MovementTestWorld.GROUND_HEIGHT;
            _world.PlaceBlocksInBox(new int3(-WALL_HALF_WIDTH, floor, WALL_Z), new int3(WALL_HALF_WIDTH, floor + WALL_HEIGHT, WALL_Z), block);
        }

        private void ApplyRule(TargetRule rule, GameEntity wolf, GameEntity player)
        {
            switch (rule)
            {
                case TargetRule.Invisible:
                    MakeInvisible(player);
                    break;

                case TargetRule.Ally:
                    ulong playerBit = MobFactionRules.BitOf(MobFaction.Players);
                    wolf.ReplaceMobFaction(wolf.mobFaction.Value, wolf.mobFaction.FriendlyFactions | playerBit,
                        wolf.mobFaction.HostileFactions & ~playerBit);
                    break;

                case TargetRule.Dead:
                    player.isDead = true;
                    break;

                case TargetRule.Ignored:
                    wolf.AddMobIgnoredTarget(player.networkId.Value, uint.MaxValue);
                    break;

                case TargetRule.ReturningHome:
                    for (int index = 0; index < _behaviour.StateCount; index++)
                    {
                        if (_behaviour.StateAt(index).Name != MobBehaviourDefaults.RETURN_HOME)
                            continue;

                        wolf.ReplaceMobBehaviourState(index, START_TICK, START_TICK);

                        return;
                    }

                    Assert.Fail("в графе нет возврата домой");
                    break;
            }
        }

        private void MakeInvisible(GameEntity player)
        {
            foreach (StatusDefinition status in _catalog.Definitions.Statuses)
            {
                foreach (LastingEffectData effect in status.LastingEffects)
                {
                    if (effect is InvisibilityLastingEffectData == false)
                        continue;

                    StatusApplier.Apply(player, status, player.networkId.Value, 1f, START_TICK);

                    return;
                }
            }

            Assert.Fail("в каталоге нет невидимости");
        }

        private CombatActionDefinition FindBite()
        {
            foreach (CombatActionDefinition action in _catalog.Definitions.Actions)
            {
                if (action != null && action.name == "WolfBite")
                    return action;
            }

            Assert.Fail("в каталоге нет WolfBite");

            return null;
        }

        private void Tick(uint tick)
        {
            if (_world.Game.hasSimulationTick)
                _world.Game.ReplaceSimulationTick((int)tick);
            else
                _world.Game.SetSimulationTick((int)tick);

            _systems.Execute();
            _systems.Cleanup();
        }
    }
}
