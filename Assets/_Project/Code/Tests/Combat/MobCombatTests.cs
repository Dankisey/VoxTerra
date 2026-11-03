using System.Collections.Generic;
using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class MobCombatTests
    {
        private const string WOLF_BITE_NAME = "WolfBite";
        private const ushort SPECIES_ID = 1;
        private const ushort OTHER_ATTACK_ID = 999;
        private const uint START_TICK = 100u;
        private const float FACING_FORWARD = 0f;
        private const float PLAYER_HEALTH = 100f;
        private const float PLAYER_RADIUS = 0.4f;
        private const float PLAYER_HEIGHT = CharacterRigConstants.SHAPE_HEIGHT;
        private const byte PLAYER_TEAM = 0;
        private const float WITHIN_BITE = 1.2f;
        private const float HIT_ON_MOB = 40f;
        private const int STAGGER_TICKS = 10;
        private const int TICKS_AFTER_ACTION = 3;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private CombatActionDefinition _bite;
        private MobSpeciesDefinition _species;
        private NetworkIdAllocator _networkIds;
        private MobSettings _mobSettings;
        private MobEntityFactory _mobs;
        private ResolveCharacterCapabilitiesSystem _capabilities;
        private Systems _systems;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly MobAttackStarter _mobAttackStarter;
        private readonly MobBehaviourDefaults _mobBehaviourDefaults;
        private readonly MobSettingsValidator _mobSettingsValidator;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly PlayerInteraction _playerInteraction;
        private readonly TeamRelation _teamRelation;
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly StrikeVolumeFinder _strikeVolumeFinder;
        private readonly ActionEventRecorder _actionEventRecorder = new ActionEventRecorder(actionEventRulesDependency: new ActionEventRules());
        private readonly ActionEventRules _actionEventRules = new ActionEventRules();
        private readonly CombatModeRules _combatModeRules = new CombatModeRules();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobCombatTests()
        {
            _bodyHitboxFinder = _testComposition.Get<BodyHitboxFinder>();
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
            _strikeVolumeFinder = _testComposition.Get<StrikeVolumeFinder>();
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _mobAttackStarter = _testComposition.Get<MobAttackStarter>();
            _mobBehaviourDefaults = _testComposition.Get<MobBehaviourDefaults>();
            _mobSettingsValidator = _testComposition.Get<MobSettingsValidator>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
            _playerInteraction = _testComposition.Get<PlayerInteraction>();
            _teamRelation = _testComposition.Get<TeamRelation>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _capabilities = new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                windupTrackingDependency: _testComposition.Get<WindupTracking>()
            );
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _bite = FindBaselineAction(WOLF_BITE_NAME);
            _species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, _bite);
            _networkIds = new NetworkIdAllocator(_contexts);
            _mobSettings = ScriptableObject.CreateInstance<MobSettings>();
            _mobs = new MobEntityFactory(_contexts, _networkIds, _catalog, _mobSettings);

            _systems = new Systems();
            _systems.Add(_capabilities);
            _systems.Add(new AdvanceMobActionsSystem(_contexts, _catalog, _mobSettings,
                    characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                    combatActionStateMachineDependency: _combatActionStateMachine,
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    windupTrackingDependency: _testComposition.Get<WindupTracking>(),
                    bodyHitboxFinder: _bodyHitboxFinder,
                    combatHitQuery: _combatHitQuery,
                    strikeVolumeFinder: _strikeVolumeFinder,
                    actionEventRules: _actionEventRules,
                    actionEventRecorder: _actionEventRecorder
                ));
            _systems.Add(_capabilities);
            _systems.Add(new FireActionInstructionsSystem(_contexts, new EmptyWorld(), _catalog,
                    actionEventRecorderDependency: _testComposition.Get<ActionEventRecorder>(),
                    actionEventRulesDependency: _testComposition.Get<ActionEventRules>(),
                    actionStepTimingDependency: _testComposition.Get<ActionStepTiming>(),
                    actionTriggerClockDependency: _testComposition.Get<ActionTriggerClock>(),
                    aimedTargetRulesDependency: _testComposition.Get<AimedTargetRules>(),
                    chargedShotsDependency: _testComposition.Get<ChargedShots>(),
                    combatActionSourceDependency: _testComposition.Get<CombatActionSource>(),
                    combatAimOriginDependency: _testComposition.Get<CombatAimOrigin>(),
                    combatEffectEmitterDependency: _testComposition.Get<CombatEffectEmitter>(),
                    combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                    combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>(),
                    combatPoseGeometryDependency: _testComposition.Get<CombatPoseGeometry>(),
                    combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>(),
                    combatTargetingModulesDependency: _testComposition.Get<CombatTargetingModules>(),
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    lookDirectionDependency: _testComposition.Get<LookDirection>(),
                    teamRelationDependency: _teamRelation,
                    voxelRaycastDependency: _testComposition.Get<VoxelRaycast>(),
                    abilityAimCalculatorDependency: new AbilityAimCalculator(
                        claimedAimPoint: _testComposition.Get<ClaimedAimPoint>(),
                        modules: _testComposition.Get<CombatTargetingModules>(),
                        lookDirection: _testComposition.Get<LookDirection>(),
                        aimOrigin: _testComposition.Get<CombatAimOrigin>()
                    )
                ));
            _systems.Add(new ValidateDamageRequestsSystem(_contexts, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()));
            _systems.Add(new FilterDamageByPvPSystem(_contexts, playerInteractionDependency: _playerInteraction));
            _systems.Add(new FilterInvulnerableDamageSystem(_contexts, _catalog, combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>()));
            _systems.Add(new ApplyDamageSystem(_contexts, _catalog,
                    combatDamageDependency: _testComposition.Get<CombatDamage>(),
                    combatInvisibilityDependency: _testComposition.Get<CombatInvisibility>(),
                    combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>(),
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    combatModeRules: _combatModeRules
                ));
            _systems.Add(new MarkDeadSystem(_contexts, _catalog, combatActionStateMachine: _combatActionStateMachine));
            _systems.Add(_capabilities);
            _systems.Add(new CleanupDamageRequestsSystem(_contexts));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_mobSettings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void Mob_TakesDamageThroughTheCommonPipelineAndDies()
        {
            GameEntity player = CreatePlayer(new float3(0f, 0f, -WITHIN_BITE));
            GameEntity mob = CreateMob(float3.zero);
            float maxHealth = mob.health.Max;

            RequestDamage(mob, player, HIT_ON_MOB);
            Tick(START_TICK);

            Assert.That(mob.health.Current, Is.EqualTo(maxHealth - HIT_ON_MOB));
            Assert.That(mob.isDead, Is.False);

            RequestDamage(mob, player, maxHealth);
            Tick(START_TICK + 1u);

            Assert.That(mob.health.Current, Is.EqualTo(0f));
            Assert.That(mob.isDead, Is.True);
            Assert.That(mob.isCanMove, Is.False);
            Assert.That(mob.isCanPerformCombatActions, Is.False);
            Assert.That(mob.isCanJump, Is.False);
            Assert.That(mob.isAlive, Is.False);
            Assert.That(mob.deathTick.Value, Is.EqualTo(START_TICK + 1u));
            Assert.That(mob.combatActionState.Value.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Dead));
        }

        [Test]
        public void HitOnADeadMob_DoesNotLand()
        {
            GameEntity player = CreatePlayer(new float3(0f, 0f, -WITHIN_BITE));
            GameEntity mob = CreateMob(float3.zero);

            RequestDamage(mob, player, mob.health.Max);
            Tick(START_TICK);
            uint killingHitTick = mob.lastDamagedTick.Value;

            RequestDamage(mob, player, HIT_ON_MOB);
            SetTick(START_TICK + 1u);
            _systems.Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageApplied).count, Is.EqualTo(0));
            Assert.That(mob.lastDamagedTick.Value, Is.EqualTo(killingHitTick));
            Assert.That(mob.health.Current, Is.EqualTo(0f));

            _systems.Cleanup();
        }

        [Test]
        public void MobNetworkId_DoesNotCollideWithPlayers()
        {
            GameEntity player = CreatePlayer(float3.zero);
            GameEntity first = CreateMob(new float3(3f, 0f, 0f));
            GameEntity second = CreateMob(new float3(-3f, 0f, 0f));
            HashSet<uint> ids = new HashSet<uint> { player.networkId.Value };

            Assert.That(ids.Add(first.networkId.Value), Is.True, "First mob received the player's ID");
            Assert.That(ids.Add(second.networkId.Value), Is.True, "Second mob reused another actor's ID");
            Assert.That(_contexts.game.GetEntityWithNetworkId(first.networkId.Value), Is.SameAs(first));
            Assert.That(_contexts.game.GetEntityWithNetworkId(player.networkId.Value), Is.SameAs(player));
        }

        [Test]
        public void MobBite_ReachesAnEnemyPlayer()
        {
            GameEntity mob = CreateMob(float3.zero);
            GameEntity player = CreatePlayer(new float3(0f, 0f, WITHIN_BITE));

            bool isStarted = TryStartBite(mob, START_TICK);
            RunWholeBite();

            Assert.That(isStarted, Is.True);
            Assert.That(player.health.Current, Is.LessThan(PLAYER_HEALTH), "Bite did not reach the player");
        }

        [Test]
        public void Mob_IsNotAnAllyOfAPlayerWithPvPOff()
        {
            GameEntity mob = CreateMob(float3.zero);
            GameEntity player = CreatePlayer(new float3(0f, 0f, WITHIN_BITE));

            Assert.That(_teamRelation.AreAllies(mob, player), Is.False);
            Assert.That(_playerInteraction.CanDamage(player, mob), Is.True);
            Assert.That(_playerInteraction.CanDamage(mob, player), Is.True);
            Assert.That(_playerInteraction.CanAffect(player, mob), Is.True);
        }

        [TestCase(MobFactionRelation.Neutral, false)]
        [TestCase(MobFactionRelation.Friendly, true)]
        public void PeacefulFactionMembers_AreSkippedByTheBite(MobFactionRelation relation, bool areAllies)
        {
            _mobSettings.FactionById(_species.Faction).WithWithinFactionRelation(relation);
            GameEntity biter = CreateMob(float3.zero);
            GameEntity packmate = CreateMob(new float3(0f, 0f, WITHIN_BITE));
            float packmateHealth = packmate.health.Current;

            TryStartBite(biter, START_TICK);
            RunWholeBite();

            Assert.That(_teamRelation.AreAllies(biter, packmate), Is.EqualTo(areAllies));
            Assert.That(_teamRelation.AreEnemies(biter, packmate), Is.False);
            Assert.That(packmate.health.Current, Is.EqualTo(packmateHealth));
        }

        [Test]
        public void StaggeredMob_CannotStartABite()
        {
            GameEntity mob = CreateMob(float3.zero);
            CombatActionState staggered = _combatActionStateMachine.Staggered(mob.combatActionState.Value, START_TICK, STAGGER_TICKS);
            mob.ReplaceCombatActionState(staggered);

            bool isStarted = TryStartBite(mob, START_TICK + 1u);

            Assert.That(isStarted, Is.False);
        }

        [Test]
        public void MobBite_EndsAfterItsPhasesAndLeavesTheMobFreeToBiteAgain()
        {
            GameEntity mob = CreateMob(float3.zero);

            TryStartBite(mob, START_TICK);
            RunWholeBite();

            Assert.That(mob.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(_combatActionStateMachine.CanStartAction(mob.combatActionState.Value), Is.True);
        }

        [Test]
        public void CombatHistory_RecordsMobs()
        {
            GameEntity mob = CreateMob(float3.zero);
            CombatHistory history = new CombatHistory();
            RecordCombatHistorySystem record = new RecordCombatHistorySystem(_contexts, history, _catalog, combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>());

            SetTick(START_TICK);
            record.Execute();

            Assert.That(history.TryGetPose(START_TICK, mob.networkId.Value, out CombatHistoryPose pose), Is.True);
            Assert.That(pose.IsAlive, Is.True);
        }

        [Test]
        public void PlayerTeamPicker_NeverGivesAPlayerTheCreatureTeam()
        {
            PlayerTeamPicker teams = new PlayerTeamPicker(_contexts);

            for (int team = 0; team < CombatTeams.CREATURES; team++)
                CreateTeamOnlyPlayer((byte)team);

            Assert.That(teams.FreeTeam(), Is.Not.EqualTo(CombatTeams.CREATURES));
        }

        [Test]
        public void MobSettingsValidator_RejectsAnAttackMissingFromTheCatalog()
        {
            CombatActionDefinition stranger = _combatActionDefinitionCreator.Create(OTHER_ATTACK_ID);
            MobSpeciesDefinition species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, stranger);
            MobSettings settings = ScriptableObject.CreateInstance<MobSettings>();
            settings.AddSpeciesForAuthoring(species);
            List<string> errors = new List<string>();

            bool isValid = _mobSettingsValidator.TryValidate(settings, _catalog.Definitions, errors);

            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(species);
            Object.DestroyImmediate(stranger);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void MobSettingsValidator_RejectsAReachCheckOnAnActionWithoutAVolume()
        {
            CombatActionDefinition shapeless = _combatActionDefinitionCreator.Create(OTHER_ATTACK_ID);
            MobSpeciesDefinition species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, shapeless);
            species.ApplyAttacksForAuthoring(new MobAttackOption(shapeless, MobAttackOption.DEFAULT_MAX_DISTANCE).WithIsReachChecked());
            MobSettings settings = ScriptableObject.CreateInstance<MobSettings>();
            settings.AddSpeciesForAuthoring(species);
            List<string> errors = new List<string>();
            _mobSettingsValidator.TryValidate(settings, _catalog.Definitions, errors);

            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(species);
            Object.DestroyImmediate(shapeless);

            Assert.That(errors.Exists(error => error.Contains("cannot check reach")), Is.True, string.Join("\n", errors));
        }

        [TestCase(1.5f, 10)]
        [TestCase(0.5f, -1)]
        public void MobSettingsValidator_RejectsALeadOutsideItsRange(float share, int maxTicks)
        {
            CombatActionDefinition attack = _combatActionDefinitionCreator.Create(OTHER_ATTACK_ID);
            MobSpeciesDefinition species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, attack);
            species.ApplyAttacksForAuthoring(new MobAttackOption(attack, MobAttackOption.DEFAULT_MAX_DISTANCE).WithLead(share, maxTicks));
            MobSettings settings = ScriptableObject.CreateInstance<MobSettings>();
            settings.AddSpeciesForAuthoring(species);
            List<string> errors = new List<string>();
            _mobSettingsValidator.TryValidate(settings, _catalog.Definitions, errors);

            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(species);
            Object.DestroyImmediate(attack);

            Assert.That(errors.Exists(error => error.Contains("lead share")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void MobSettingsValidator_AcceptsTheBaselineBite()
        {
            MobPathSettings paths = ScriptableObject.CreateInstance<MobPathSettings>();
            MobBehaviourDefinition behaviour = _mobBehaviourDefaults.CreateWolf(_mobBehaviourDefaults.FindReturnHomeShield(_catalog.Definitions));
            _species.ApplyPathSettingsForAuthoring(paths);
            _species.ApplyBehaviourForAuthoring(behaviour);
            MobSettings settings = ScriptableObject.CreateInstance<MobSettings>();
            settings.AddSpeciesForAuthoring(_species);
            List<string> errors = new List<string>();

            bool isValid = _mobSettingsValidator.TryValidate(settings, _catalog.Definitions, errors);

            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(paths);
            Object.DestroyImmediate(behaviour);

            Assert.That(isValid, Is.True, string.Join("\n", errors));
        }

        [Test]
        public void MobSettingsValidator_RejectsASpeciesWithoutBehaviour()
        {
            MobSettings settings = ScriptableObject.CreateInstance<MobSettings>();
            settings.AddSpeciesForAuthoring(_species);
            List<string> errors = new List<string>();

            bool isValid = _mobSettingsValidator.TryValidate(settings, _catalog.Definitions, errors);

            Object.DestroyImmediate(settings);

            Assert.That(isValid, Is.False);
            Assert.That(errors, Has.Some.Contains("behavior is missing"));
        }

        [Test]
        public void MobSettingsValidator_RejectsASpeciesWithoutPathSettings()
        {
            MobSettings settings = ScriptableObject.CreateInstance<MobSettings>();
            settings.AddSpeciesForAuthoring(_species);
            List<string> errors = new List<string>();

            bool isValid = _mobSettingsValidator.TryValidate(settings, _catalog.Definitions, errors);

            Object.DestroyImmediate(settings);

            Assert.That(isValid, Is.False);
            Assert.That(errors, Has.Some.Contains("path settings"));
        }

        [Test]
        public void MobFactory_GivesTheMobThePathRulesOfItsBody()
        {
            MobPathSettings paths = ScriptableObject.CreateInstance<MobPathSettings>();
            paths.ApplyMovesForAuthoring(fallBlocks: 2, jumpBlocks: 3, climbBlocks: 0);
            _species.ApplyPathSettingsForAuthoring(paths);

            GameEntity mob = CreateMob(float3.zero);

            Object.DestroyImmediate(paths);

            Assert.That(mob.hasPathAgent, Is.True);
            Assert.That(mob.pathAgent.Value.Radius, Is.EqualTo(_species.Radius));
            Assert.That(mob.pathAgent.Value.Height, Is.EqualTo(_species.Height));
            Assert.That(mob.pathAgent.Value.StepBlocks, Is.EqualTo(1), "Path step matches movement step");
            Assert.That(mob.pathAgent.Value.FallBlocks, Is.EqualTo(2));
            Assert.That(mob.pathAgent.Value.JumpBlocks, Is.EqualTo(3));
        }

        [Test]
        public void StaggeredMob_ReopensItsAttackExactlyAtPhaseEndsAtTick()
        {
            GameEntity mob = CreateMob(float3.zero);
            uint endsAtTick = START_TICK + STAGGER_TICKS;
            mob.ReplaceCombatActionState(_combatActionStateMachine.Staggered(mob.combatActionState.Value, START_TICK, STAGGER_TICKS)
            );

            for (uint tick = START_TICK; tick < endsAtTick; tick++)
            {
                Tick(tick);

                Assert.That(mob.isCanPerformCombatActions, Is.False, "tick " + tick);
                Assert.That(TryStartBite(mob, tick), Is.False, "Bite started before interruption ended");
            }

            Tick(endsAtTick);

            Assert.That(mob.isCanPerformCombatActions, Is.True);
            Assert.That(TryStartBite(mob, endsAtTick), Is.True);
            Assert.That(mob.combatActionState.Value.ActionStartedAtTick, Is.EqualTo(endsAtTick));
        }

        [Test]
        public void StaggeredMob_ResumesMovementAndJumpExactlyAtPhaseEndsAtTick()
        {
            const float JUMP_SPEED = 9f;

            GameEntity mob = CreateMob(float3.zero);
            uint endsAtTick = START_TICK + STAGGER_TICKS;
            mob.ReplaceCombatActionState(_combatActionStateMachine.Staggered(mob.combatActionState.Value, START_TICK, STAGGER_TICKS)
            );
            mob.ReplaceDirection(new float3(0f, 0f, 1f));
            mob.ReplaceJumpSpeed(JUMP_SPEED);
            mob.isGrounded = true;
            mob.isJumpSelfRequest = true;
            Systems movement = new Systems();
            movement.Add(_capabilities);
            movement.Add(new AdvanceMobActionsSystem(_contexts, _catalog, _mobSettings,
                    characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                    combatActionStateMachineDependency: _combatActionStateMachine,
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    windupTrackingDependency: _testComposition.Get<WindupTracking>(),
                    bodyHitboxFinder: _bodyHitboxFinder,
                    combatHitQuery: _combatHitQuery,
                    strikeVolumeFinder: _strikeVolumeFinder,
                    actionEventRules: _actionEventRules,
                    actionEventRecorder: _actionEventRecorder
                ));
            movement.Add(_capabilities);
            movement.Add(new ApplyMoveDirectionSystem(_contexts, movementStepDependency: _testComposition.Get<MovementStep>()));
            movement.Add(new ApplyJumpSystem(_contexts, movementStepDependency: _testComposition.Get<MovementStep>()));
            movement.Initialize();

            SetTick(endsAtTick - 1u);
            movement.Execute();

            Assert.That(mob.velocity.Value, Is.EqualTo(float3.zero));
            Assert.That(mob.isGrounded, Is.True);
            Assert.That(mob.isJumpSelfRequest, Is.False);

            mob.isJumpSelfRequest = true;
            SetTick(endsAtTick);
            movement.Execute();

            Assert.That(mob.velocity.Value.z, Is.EqualTo(mob.moveSpeed.Value));
            Assert.That(mob.velocity.Value.y, Is.EqualTo(JUMP_SPEED));
            Assert.That(mob.isGrounded, Is.False);
            Assert.That(mob.isJumpSelfRequest, Is.False);
            movement.TearDown();
        }

        private CombatActionDefinition FindBaselineAction(string actionName)
        {
            foreach (CombatActionDefinition action in _catalog.Definitions.Actions)
            {
                if (action != null && action.name == actionName)
                    return action;
            }

            Assert.Fail("Starter catalog lacks action " + actionName);

            return null;
        }

        private bool TryStartBite(GameEntity mob, uint tick)
        {
            _capabilities.Execute();

            return _mobAttackStarter.TryStart(mob, _bite, tick, FACING_FORWARD);
        }

        private GameEntity CreateMob(float3 feet)
        {
            return _mobs.Create(_species, new MobSpawn(feet, FACING_FORWARD));
        }

        private GameEntity CreatePlayer(float3 feet)
        {
            GameEntity entity = _contexts.game.CreateEntity();

            entity.AddNetworkId(_networkIds.Allocate());
            entity.isPlayer = true;
            entity.AddPosition(feet);
            entity.AddRotation(quaternion.identity);
            entity.AddCapsuleShape(PLAYER_RADIUS, PLAYER_HEIGHT);
            entity.AddHealth(PLAYER_HEALTH, PLAYER_HEALTH);
            entity.AddLastDamagedTick(0u);
            entity.AddDeathTick(0u);
            entity.AddTeamId(PLAYER_TEAM);
            entity.AddPvPEnabled(false);
            entity.AddCombatActionState(_combatActionStateMachine.Idle);
            entity.AddCombatStatuses(default(CombatStatusBuffer));

            return entity;
        }

        private void CreateTeamOnlyPlayer(byte teamId)
        {
            GameEntity entity = _contexts.game.CreateEntity();
            entity.isPlayer = true;
            entity.AddTeamId(teamId);
        }

        private void RequestDamage(GameEntity target, GameEntity source, float amount)
        {
            _contexts.game.CreateEntity().AddDamageRequest(
                target.networkId.Value,
                source.networkId.Value,
                amount,
                CombatSourceKind.Action,
                (ushort)CombatActionId.Katana,
                0,
                0,
                START_TICK,
                0u,
                false
            );
        }

        private void RunWholeBite()
        {
            int length = _bite.WindupTicks + _bite.ActiveTicks + _bite.RecoveryTicks + _bite.FinishTicks + TICKS_AFTER_ACTION;

            for (uint tick = START_TICK; tick <= START_TICK + (uint)length; tick++)
                Tick(tick);
        }

        private void Tick(uint tick)
        {
            SetTick(tick);
            _systems.Execute();
            _systems.Cleanup();
        }

        private void SetTick(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);
        }

        private sealed class EmptyWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition)
            {
                return BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return false;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
