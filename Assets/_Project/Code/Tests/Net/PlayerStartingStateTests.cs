using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Prediction;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class PlayerStartingStateTests
    {
        private const ushort ABILITY_ID = 1;
        private const byte ABILITY_CHARGES = 2;
        private const ushort MOVE_SPEED_STAT_ID = 1;
        private const ushort SWIM_SHARE_STAT_ID = 2;
        private const float BASE_MOVE_SPEED = 6f;
        private const float RESOLVED_MOVE_SPEED = 4.5f;
        private const float SWIM_SPEED_SHARE = 0.8f;
        private const float RADIUS = 0.4f;
        private const float HEIGHT = 1.9375f;
        private const float STEP_HEIGHT = 1f;
        private const float STEP_SPEED = 6f;
        private const float JUMP_SPEED = 9f;
        private const float RECEIVED_HEALTH = 37f;

        private readonly List<Object> _assets = new List<Object>();

        private CombatCatalog _catalog;
        private Contexts _contexts;

        [SetUp]
        public void SetUp()
        {
            AbilityDefinition ability = AbilityDefinition.Create(ABILITY_ID, new SelfCombatTargetingData())
                .WithMaxCharges(ABILITY_CHARGES);
            StatDefinition moveSpeed = StatDefinition.Create(MOVE_SPEED_STAT_ID, CombatStatKind.MoveSpeed, BASE_MOVE_SPEED);
            StatDefinition swimShare = StatDefinition.Create(SWIM_SHARE_STAT_ID, CombatStatKind.SwimSpeedShare, SWIM_SPEED_SHARE);
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(new CombatCatalogData(
                abilities: new[] { ability },
                statuses: null,
                stats: new[] { moveSpeed, swimShare },
                damageTypes: null,
                weapons: null,
                projectiles: null
            ));
            _assets.Add(ability);
            _assets.Add(moveSpeed);
            _assets.Add(swimShare);
            _assets.Add(_catalog);
            _contexts = new Contexts();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object asset in _assets)
                Object.DestroyImmediate(asset);

            _assets.Clear();
        }

        [Test]
        public void Write_GivesTheServerEntityEveryComponentTheOwnerStepReads()
        {
            GameEntity entity = _contexts.game.CreateEntity();
            AddServerData(entity);

            new PlayerStartingStateWriter(_catalog.Definitions).Write(entity, float3.zero, quaternion.identity);

            Assert.DoesNotThrow(() => PlayerEntityStateCopier.Read(entity));
            Assert.That(entity.isPredictedMovement, Is.True);
            Assert.That(entity.abilityCharges.AbilityOne, Is.EqualTo(ABILITY_CHARGES));
            Assert.That(entity.moveSpeed.Value, Is.EqualTo(RESOLVED_MOVE_SPEED));
            Assert.That(entity.swimSpeedShare.Value, Is.EqualTo(SWIM_SPEED_SHARE));
        }

        [Test]
        public void Write_KeepsComponentsTheMirrorAlreadyReceived()
        {
            GameEntity mirror = CreateMirror();
            AddServerData(mirror);
            mirror.AddHealth(RECEIVED_HEALTH, _catalog.Definitions.Health.MaxHealth);

            new PlayerStartingStateWriter(_catalog.Definitions).Write(mirror, float3.zero, quaternion.identity);

            Assert.That(mirror.health.Current, Is.EqualTo(RECEIVED_HEALTH));
        }

        [TestCase(nameof(GameEntity.capsuleShape))]
        [TestCase(nameof(GameEntity.stepUp))]
        [TestCase(nameof(GameEntity.jumpSpeed))]
        [TestCase(nameof(GameEntity.combatStats))]
        [TestCase(nameof(GameEntity.abilityLoadout))]
        public void OwnMirror_StartsPredicting_OnlyAfterTheLastServerComponentArrives(string lastArrived)
        {
            GameEntity mirror = CreateMirror();
            PlayerPredictionRunner runner = new PlayerPredictionRunner(mirror, _contexts.game, null, null, _catalog);
            AddServerData(mirror, except: lastArrived);

            runner.CompleteOwnMirrorIfReady(float3.zero, quaternion.identity);

            Assert.That(mirror.isPredictedMovement, Is.False);
            Assert.That(runner.CanStep, Is.False);

            AddServerData(mirror, only: lastArrived);
            runner.CompleteOwnMirrorIfReady(float3.zero, quaternion.identity);

            Assert.That(mirror.isPredictedMovement, Is.True);
            Assert.That(mirror.isLocalPlayer, Is.True);
            Assert.That(runner.CanStep, Is.True);
            Assert.That(mirror.abilityCharges.AbilityOne, Is.EqualTo(ABILITY_CHARGES));
            Assert.That(mirror.moveSpeed.Value, Is.EqualTo(RESOLVED_MOVE_SPEED));
        }

        [Test]
        public void BodyReader_TakesEveryFieldFromComponents()
        {
            GameEntity entity = _contexts.game.CreateEntity();
            AddServerData(entity);

            MovementBody body = MovementBodyReader.Read(entity);

            Assert.That(body.Radius, Is.EqualTo(RADIUS));
            Assert.That(body.Height, Is.EqualTo(HEIGHT));
            Assert.That(body.Speed, Is.EqualTo(BASE_MOVE_SPEED));
            Assert.That(body.JumpSpeed, Is.EqualTo(JUMP_SPEED));
            Assert.That(body.StepHeight, Is.EqualTo(STEP_HEIGHT));
            Assert.That(body.StepSpeed, Is.EqualTo(STEP_SPEED));
        }

        private GameEntity CreateMirror()
        {
            GameEntity mirror = _contexts.game.CreateEntity();
            mirror.isClientMirror = true;

            return mirror;
        }

        private void AddServerData(GameEntity entity, string except = null, string only = null)
        {
            bool ShouldAdd(string name) => only != null ? name == only : name != except;

            if (ShouldAdd(nameof(GameEntity.capsuleShape)))
                entity.AddCapsuleShape(RADIUS, HEIGHT);

            if (ShouldAdd(nameof(GameEntity.stepUp)))
                entity.AddStepUp(STEP_HEIGHT, STEP_SPEED);

            if (ShouldAdd(nameof(GameEntity.jumpSpeed)))
                entity.AddJumpSpeed(JUMP_SPEED);

            if (ShouldAdd(nameof(GameEntity.combatStats)))
                entity.AddCombatStats(SlowedStats());

            if (ShouldAdd(nameof(GameEntity.abilityLoadout)))
                entity.AddAbilityLoadout(ABILITY_ID, 0, 0);
        }

        private CombatStatBuffer SlowedStats()
        {
            CombatStatBuffer stats = CombatStatBuffer.FromDefinitions(_catalog.Definitions.Stats);
            stats.SetResolvedIfPresent(CombatStatKind.MoveSpeed, RESOLVED_MOVE_SPEED);

            return stats;
        }
    }
}
