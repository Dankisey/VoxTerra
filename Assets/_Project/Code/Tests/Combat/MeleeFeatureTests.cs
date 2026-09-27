using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Melee.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Авторитетная катана: cleave, порядок целей и память попаданий.</summary>
    [TestFixture]
    public sealed class MeleeFeatureTests
    {
        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyM5BaselineForAuthoring();
            _systems = new Systems();
            _systems.Add(new CreateKatanaDamageRequestsSystem(_contexts, new TestWorld(), _catalog));
            _systems.Add(new DestroyExpiredMeleeHitRecordsSystem(_contexts));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void Execute_CleavesTargetsInNetworkIdOrderAndHitsEachOnlyOnce()
        {
            CreateAttacker(10u, 1u);
            CreateTarget(3u, new float3(0f, 1f, 0.65f));
            CreateTarget(2u, new float3(0.2f, 1f, 0.7f));

            Execute(5u);

            GameEntity[] requests = _contexts.game.GetGroup(GameMatcher.DamageRequest).GetEntities();

            Assert.That(requests.Length, Is.EqualTo(2));
            Assert.That(requests[0].damageRequest.TargetNetworkId, Is.EqualTo(2u));
            Assert.That(requests[1].damageRequest.TargetNetworkId, Is.EqualTo(3u));

            Execute(6u);

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(2));
            Assert.That(_contexts.game.GetGroup(GameMatcher.MeleeHitRecord).count, Is.EqualTo(2));
        }

        [Test]
        public void Execute_WallBlocksKatanaDamageRequest()
        {
            _systems.TearDown();
            _systems = new Systems();
            _systems.Add(new CreateKatanaDamageRequestsSystem(_contexts, new TestWorld(new int3(0, 1, 1)), _catalog));
            _systems.Add(new DestroyExpiredMeleeHitRecordsSystem(_contexts));
            _systems.Initialize();

            CreateAttacker(10u, 3u);
            CreateTarget(2u, new float3(0f, 1f, 1.1f));

            Execute(5u);

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
        }

        [Test]
        public void Execute_HitsTheHistoricalTargetAfterItMoved()
        {
            CombatHistory history = new CombatHistory();
            history.BeginTick(3u);
            history.Record(Pose(10u, new float3(0f, 1f, 0f), false));
            history.Record(Pose(2u, new float3(0f, 1f, 0.7f), false));
            _systems.TearDown();
            _systems = new Systems();
            _systems.Add(new CreateKatanaDamageRequestsSystem(_contexts, new TestWorld(), _catalog, history));
            _systems.Initialize();

            GameEntity attacker = CreateAttacker(10u, 4u);
            attacker.ReplaceCombatActionState(
                (ushort)CombatActionId.Katana,
                (byte)CombatActionPhase.Active,
                5u,
                7u,
                3u,
                4u,
                0,
                0f,
                3u,
                7);
            GameEntity target = CreateTarget(2u, new float3(12f, 1f, 0f));
            _contexts.game.ReplaceSimulationTick(5);

            _systems.Execute();

            GameEntity[] requests = _contexts.game.GetGroup(GameMatcher.DamageRequest).GetEntities();

            Assert.That(requests.Length, Is.EqualTo(1));
            Assert.That(requests[0].damageRequest.TargetNetworkId, Is.EqualTo(target.networkId.Value));
            Assert.That(requests[0].isDamageHistoricalStateValidated, Is.True);
        }

        [Test]
        public void Execute_DoesNotHitTargetInvulnerableAtClaimedTick()
        {
            CombatHistory history = new CombatHistory();
            history.BeginTick(3u);
            history.Record(Pose(10u, new float3(0f, 1f, 0f), false));
            history.Record(Pose(2u, new float3(0f, 1f, 0.7f), true));
            _systems.TearDown();
            _systems = new Systems();
            _systems.Add(new CreateKatanaDamageRequestsSystem(_contexts, new TestWorld(), _catalog, history));
            _systems.Initialize();

            GameEntity attacker = CreateAttacker(10u, 4u);
            attacker.ReplaceCombatActionState(
                (ushort)CombatActionId.Katana,
                (byte)CombatActionPhase.Active,
                5u,
                7u,
                3u,
                4u,
                0,
                0f,
                3u,
                7);
            CreateTarget(2u, new float3(0f, 1f, 0.7f));
            _contexts.game.ReplaceSimulationTick(5);

            _systems.Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
        }

        [Test]
        public void SmokeInvulnerability_BlocksKatanaHit()
        {
            const uint TICK = 5u;
            const uint SMOKE_ENDS_AT_TICK = 100u;

            CombatHistory history = new CombatHistory();
            _systems.TearDown();
            _systems = new Systems();
            _systems.Add(new RecordCombatHistorySystem(_contexts, history, _catalog));
            _systems.Add(new CreateKatanaDamageRequestsSystem(_contexts, new TestWorld(), _catalog, history));
            _systems.Initialize();

            GameEntity attacker = CreateAttacker(10u, 4u);
            attacker.AddRotation(quaternion.identity);
            attacker.AddCapsuleShape(0.4f, 1.6875f);
            attacker.AddHealth(100f, 100f);
            attacker.ReplaceCombatActionState(
                (ushort)CombatActionId.Katana,
                (byte)CombatActionPhase.Active,
                TICK,
                7u,
                TICK,
                4u,
                0,
                0f,
                TICK,
                7
            );

            GameEntity target = CreateTarget(2u, new float3(0f, 1f, 0.7f));
            target.AddRotation(quaternion.identity);
            target.AddEffectInvulnerabilityUntilTick(SMOKE_ENDS_AT_TICK);

            Execute(TICK);

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
        }

        private GameEntity CreateAttacker(uint networkId, uint actionInstanceId)
        {
            GameEntity entity = _contexts.game.CreateEntity();

            entity.AddNetworkId(networkId);
            entity.AddPosition(new float3(0f, 1f, 0f));
            entity.AddCombatActionState(
                (ushort)CombatActionId.Katana,
                (byte)CombatActionPhase.Active,
                5u,
                7u,
                1u,
                actionInstanceId,
                0,
                0f,
                0u,
                0);

            return entity;
        }

        private GameEntity CreateTarget(uint networkId, float3 position)
        {
            GameEntity entity = _contexts.game.CreateEntity();

            entity.AddNetworkId(networkId);
            entity.AddPosition(position);
            entity.AddCapsuleShape(0.4f, 1.6875f);
            entity.AddHealth(100f, 100f);

            return entity;
        }

        private static CombatHistoryPose Pose(uint networkId, float3 position, bool isInvulnerable)
        {
            return new CombatHistoryPose
            {
                NetworkId = networkId,
                Position = position,
                Rotation = quaternion.identity,
                Radius = 0.4f,
                Height = 1.6875f,
                IsAlive = true,
                IsInvulnerable = isInvulnerable
            };
        }

        private void Execute(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);

            _systems.Execute();
        }

        private sealed class TestWorld : IWorld
        {
            private readonly bool _hasSolid;
            private readonly int3 _solid;

            public TestWorld()
            {
                _hasSolid = false;
            }

            public TestWorld(int3 solid)
            {
                _hasSolid = true;
                _solid = solid;
            }

            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return _hasSolid && math.all(worldPosition == _solid);
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
