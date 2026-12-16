using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Prediction;
using _Project.Code.Shared.Net.Input;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Projectile;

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
        private const float HEIGHT = CharacterRigConstants.SHAPE_HEIGHT;
        private const float STEP_HEIGHT = 1f;
        private const float JUMP_SPEED = 9f;
        private const float RECEIVED_HEALTH = 37f;

        private readonly List<Object> _assets = new List<Object>();

        private CombatCatalog _catalog;
        private Contexts _contexts;
        private readonly AbilityDefinition.AbilityDefinitionCreator _abilityDefinitionCreator;
        private readonly MovementBodyReader _movementBodyReader;
        private readonly PlayerEntityStateCopier _playerEntityStateCopier;
        private readonly StatDefinition.StatDefinitionCreator _statDefinitionCreator;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly CombatEffectModules _combatEffectModules;
        private readonly PlayerPlayingAction _playerPlayingAction;
        private readonly ProjectilePredictionKey _projectilePredictionKey;
        private readonly MovementStep _movementStep = new MovementStep();
        private readonly ProjectileFall _projectileFall = new ProjectileFall();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PlayerStartingStateTests()
        {
            _actionTriggerClock = _testComposition.Get<ActionTriggerClock>();
            _combatEffectModules = _testComposition.Get<CombatEffectModules>();
            _playerPlayingAction = _testComposition.Get<PlayerPlayingAction>();
            _projectilePredictionKey = _testComposition.Get<ProjectilePredictionKey>();
            _abilityDefinitionCreator = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>();
            _movementBodyReader = _testComposition.Get<MovementBodyReader>();
            _playerEntityStateCopier = _testComposition.Get<PlayerEntityStateCopier>();
            _statDefinitionCreator = _testComposition.Get<StatDefinition.StatDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            AbilityDefinition ability = _abilityDefinitionCreator.Create(ABILITY_ID, new SelfCombatTargetingData())
                .WithMaxCharges(ABILITY_CHARGES);
            StatDefinition moveSpeed = _statDefinitionCreator.Create(MOVE_SPEED_STAT_ID, CombatStatKind.MoveSpeed, BASE_MOVE_SPEED);
            StatDefinition swimShare = _statDefinitionCreator.Create(SWIM_SHARE_STAT_ID, CombatStatKind.SwimSpeedShare, SWIM_SPEED_SHARE);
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

            new PlayerStartingStateWriter(_catalog.Definitions,
                abilityRulesDependency: _testComposition.Get<AbilityRules>(),
                combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(),
                movementStep: _movementStep
            ).Write(entity, float3.zero, quaternion.identity);

            Assert.DoesNotThrow(() => _playerEntityStateCopier.Read(entity));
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

            new PlayerStartingStateWriter(_catalog.Definitions,
                abilityRulesDependency: _testComposition.Get<AbilityRules>(),
                combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(),
                movementStep: _movementStep
            ).Write(mirror, float3.zero, quaternion.identity);

            Assert.That(mirror.health.Current, Is.EqualTo(RECEIVED_HEALTH));
        }

        [TestCase(nameof(GameEntity.capsuleShape))]
        [TestCase(nameof(GameEntity.stepHeight))]
        [TestCase(nameof(GameEntity.jumpSpeed))]
        [TestCase(nameof(GameEntity.combatStats))]
        [TestCase(nameof(GameEntity.abilityLoadout))]
        public void OwnMirror_StartsPredicting_OnlyAfterTheLastServerComponentArrives(string lastArrived)
        {
            GameEntity mirror = CreateMirror();
            PlayerPredictionRunner runner = new PlayerPredictionRunner(mirror, _contexts.game, null, null, _catalog,
                abilityRulesDependency: _testComposition.Get<AbilityRules>(),
                combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobFactionRulesDependency: _testComposition.Get<MobFactionRules>(),
                movementBodyReaderDependency: _movementBodyReader,
                playerEntityStateCopierDependency: _playerEntityStateCopier,
                playerInteractionDependency: _testComposition.Get<PlayerInteraction>(),
                playerSimulationStepDependency: _testComposition.Get<PlayerSimulationStep>(),
                teamRelationDependency: _testComposition.Get<TeamRelation>(),
                predictedProjectile: new PredictedProjectileBuilder(
                    modules: _combatEffectModules,
                    actionTriggerClockDependency: _actionTriggerClock,
                    playerPlayingActionDependency: _playerPlayingAction,
                    projectilePredictionKeyDependency: _projectilePredictionKey,
                    projectileFall: _projectileFall
                ),
                remoteStepInputPicker: new RemoteStepInputPicker(new RemoteInputSanitizer(new LookAngleLimiter())),
                movementStep: _movementStep
            );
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

            MovementBody body = _movementBodyReader.Read(entity);

            Assert.That(body.Radius, Is.EqualTo(RADIUS));
            Assert.That(body.Height, Is.EqualTo(HEIGHT));
            Assert.That(body.Speed, Is.EqualTo(BASE_MOVE_SPEED));
            Assert.That(body.JumpSpeed, Is.EqualTo(JUMP_SPEED));
            Assert.That(body.StepHeight, Is.EqualTo(STEP_HEIGHT));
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

            if (ShouldAdd(nameof(GameEntity.stepHeight)))
                entity.AddStepHeight(STEP_HEIGHT);

            if (ShouldAdd(nameof(GameEntity.jumpSpeed)))
                entity.AddJumpSpeed(JUMP_SPEED);

            if (ShouldAdd(nameof(GameEntity.combatStats)))
                entity.AddCombatStats(SlowedStats());

            if (ShouldAdd(nameof(GameEntity.abilityLoadout)))
                entity.AddAbilityLoadout(ABILITY_ID, 0, 0);
        }

        private CombatStatBuffer SlowedStats()
        {
            CombatStatBuffer stats = new CombatStatBuffer(_catalog.Definitions.Stats);
            stats.SetResolvedIfPresent(CombatStatKind.MoveSpeed, RESOLVED_MOVE_SPEED);

            return stats;
        }
    }
}
