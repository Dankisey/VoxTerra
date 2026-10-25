using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.AI.Conditions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.World;
using _Project.Code.Tests.AI;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Pack;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class TrollMoveSetTests
    {
        private const string ATTACK_STATE = "Attack";
        private const uint START_TICK = 100u;
        private const uint ENEMY_ID = 900u;
        private const float TOLERANCE = 0.0001f;
        private const int KICK_TICKS = 12;
        private const int WINDOW_STAGGER_TICKS = 90;
        private const float KNOCKBACK_SHARE = 0.2f;
        private const int WAVE_TICKS = 15;
        private const float SPIN_DEGREES_PER_SECOND = -1080f;
        private const float CHASE_SPEED_SHARE = 1.2f;
        private const int BRAKE_TICKS = 60;
        private const int LEDGE_TICKS = 600;
        private const int PARRY_REPLY_TICKS = 30;
        private const ushort WINDOW_ACTION_ID = 990;
        private const int SCENE_SEED = 17;
        private const int SETTLE_TICKS = 5;
        private const float PLAYER_HEALTH = 100f;
        private const float FLOP_DAMAGE = 25f;
        private const float LEAP_DISTANCE = 4f;
        private const float LEAP_HEIGHT = 1f;
        private const float LANDING_SLIDE = 1f;
        private const float LEAP_HEIGHT_TOLERANCE = 0.2f;
        private const float SEATED_HEAD_DROP = 0.8f;

        private readonly float3 _feet = new float3(4f, 2f, -3f);

        private Contexts _contexts;
        private GameContext _game;
        private MobSettings _settings;
        private CombatCatalog _catalog;
        private MobSpeciesDefinition _troll;
        private MobEntityFactory _factory;
        private readonly ActionLeap _actionLeap;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly MobAttackStarter _mobAttackStarter;
        private readonly MovementStep _movementStep;
        private readonly TeamRelation _teamRelation;
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly StrikeVolumeFinder _strikeVolumeFinder;
        private readonly ActionEventRecorder _actionEventRecorder = new ActionEventRecorder(actionEventRulesDependency: new ActionEventRules());
        private readonly ActionEventRules _actionEventRules = new ActionEventRules();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly TestContentFinder _contentFinder = new TestContentFinder();
        public TrollMoveSetTests()
        {
            _bodyHitboxFinder = _testComposition.Get<BodyHitboxFinder>();
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
            _strikeVolumeFinder = _testComposition.Get<StrikeVolumeFinder>();
            _actionLeap = _testComposition.Get<ActionLeap>();
            _characterCapabilityRules = _testComposition.Get<CharacterCapabilityRules>();
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _mobAttackStarter = _testComposition.Get<MobAttackStarter>();
            _movementStep = _testComposition.Get<MovementStep>();
            _teamRelation = _testComposition.Get<TeamRelation>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _game = _contexts.game;
            _game.SetSimulationTick((int)START_TICK);
            _troll = _contentFinder.FindSpecies(MobSpeciesIds.TROLL);
            _catalog = _contentFinder.LoadGameplayAssets().CombatCatalog;
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_troll);
            _factory = new MobEntityFactory(_contexts, new NetworkIdAllocator(_contexts), _catalog, _settings);
        }

        [TearDown]
        public void TearDown()
        {
            _game.DestroyAllEntities();
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void Rows_PickTheStrikeFromAfar_TheSweepUpClose_TheFlopAJumpAway_TheTornadoesOnTheWay_AndTheThrowFarther()
        {
            Assert.That(_troll.Attacks.Count, Is.EqualTo(7));
            AssertRow(0, "TrollOverheadStrike", 3.75f, 6.75f, 3, 0);
            AssertRow(1, "TrollSweep", 0f, 5.25f, 3, 90);
            AssertRow(2, "TrollBellyFlop", 2f, 7f, 2, 240);
            AssertRow(3, "TrollTornado", 4.5f, 9.75f, 1, 600);
            AssertRow(4, "TrollLongTornado", 4.5f, 9.75f, 1, 600);
            AssertRow(5, "TrollGoblinThrow", 7f, 18f, 4, 180);
            Assert.That(_troll.Attacks[6].Action.name, Is.EqualTo("TrollRoar"));
            Assert.That(_troll.Attacks[6].IsOnlyFromBehaviour, Is.True, "Roar defines the phase transition rather than a random choice");
            Assert.That(_troll.Attacks[3].FitsCombatPhase(1), Is.False, "Short tornado only before roar");
            Assert.That(_troll.Attacks[4].FitsCombatPhase(0), Is.False, "Long tornado only after roar");

            for (int index = 0; index <= 1; index++)
                Assert.That(_troll.Attacks[index].IsReachChecked, Is.True, "Club strikes hit only within reach: " + _troll.Attacks[index].Action.name);

            Assert.That(_troll.Attacks[2].IsReachChecked, Is.False, "Belly flop leaps to impact: circle at start cannot reach the target");
            Assert.That(_troll.Attacks[3].IsReachChecked, Is.False, "Tornado moves toward the target on its own");
            Assert.That(_troll.Attacks[5].IsReachChecked, Is.False, "Ally throw arcs beyond all melee reach");
            Assert.That(_contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_OVERHEAD_STRIKE).IsUnparryable, Is.True, "Only sweep and short tornado can be parried in the melee set");
            Assert.That(_troll.KnockbackShare, Is.EqualTo(KNOCKBACK_SHARE).Within(TOLERANCE));
            Assert.That(_troll.IsStaggeredOnlyInWindows, Is.True);
            Assert.That(_troll.WindowStaggerTicks, Is.EqualTo(WINDOW_STAGGER_TICKS));
            Assert.That(_troll.HasStaggerHitbox, Is.True);
            Assert.That(_troll.StaggerHitbox.Head.Center.y, Is.LessThan(_troll.Hitbox.Head.Center.y - SEATED_HEAD_DROP), "Staggered troll sits leaning back: head is lower");
            Assert.That(_troll.StaggerHitbox.Head.Center.z, Is.LessThan(0f), "And behind the body");
        }

        [Test]
        public void Behaviour_StartsAttacking_FromWhereEveryRowFits()
        {
            float farthestStart = 0f;

            foreach (MobAttackOption row in _troll.Attacks)
                farthestStart = Mathf.Max(farthestStart, row.MinDistance);

            int attackEntries = 0;

            foreach (MobStateData state in _troll.Behaviour.States)
            {
                foreach (MobTransitionData transition in state.Transitions)
                {
                    bool isEnemyWithin = transition.Condition is TargetWithinConditionData within && within.IsInverted == false;
                    bool entersAttack = transition.TargetStateKey == ATTACK_STATE && isEnemyWithin;

                    if (entersAttack == false)
                        continue;

                    attackEntries++;
                    float entry = ((TargetWithinConditionData)transition.Condition).Distance;
                    Assert.That(entry, Is.GreaterThan(farthestStart), "Entering combat from " + state.Name + " starts closer than some row's minimum range, so that row cannot be chosen on approach");
                }
            }

            Assert.That(attackEntries, Is.GreaterThan(0), "Graph does not enter combat based on distance");
        }

        [Test]
        public void Sweep_IsAParryableArcAhead_FollowingTheTargetUntilTheCourseLocks()
        {
            CombatActionDefinition sweep = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_SWEEP);

            AssertPhases(sweep, 36, 4, 24);
            Assert.That(sweep.TracksTargetInWindup, Is.True);
            Assert.That(sweep.CourseLockTicks, Is.EqualTo(9));
            Assert.That(sweep.IsUnparryable, Is.False, "Sweep can be parried");
            TargetsInVolumeCombatTargetingData enemies = Targeting(sweep, 0);
            Assert.That(enemies.Volume.Type, Is.EqualTo(CombatHitShapeType.YawSector));
            Assert.That(enemies.Volume.Radius, Is.EqualTo(6.75f), "Club is one and a half times longer, and so is its arc");
            Assert.That(enemies.Volume.HalfAngleDegrees * 2f, Is.EqualTo(160f));
            AssertBlow(sweep, 0, 20f, 14f);
        }

        [Test]
        public void BellyFlop_IsAnUnparryableCircle_LeapingAheadOnTheLockedCourse_AndLyingHeadLow()
        {
            CombatActionDefinition flop = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_BELLY_FLOP);
            MovementSettings movement = _contentFinder.LoadGameplayAssets().MovementSettings;

            AssertPhases(flop, 45, 2, 40);
            Assert.That(flop.FinishTicks, Is.EqualTo(20), "Lies for two seconds during recovery and rises during hold");
            Assert.That(flop.IsUnparryable, Is.True);
            Assert.That(flop.HasLeap, Is.True);
            Assert.That(flop.LeapDistance, Is.EqualTo(LEAP_DISTANCE));
            Assert.That(flop.LeapHeight, Is.EqualTo(LEAP_HEIGHT));
            Assert.That(flop.IsRootedIn(CombatActionPhase.Windup), Is.False, "Turns after the target during windup");
            Assert.That(flop.TracksTargetInWindup, Is.True);
            Assert.That(flop.CourseLockTicks, Is.EqualTo(_actionLeap.AirTicksOf(flop.LeapHeight, movement.Gravity)), "Course locks at takeoff: marker and flight share the heading");
            Assert.That(flop.IsRootedIn(CombatActionPhase.Active), Is.True);
            Assert.That(flop.IsRootedIn(CombatActionPhase.Recovery), Is.True);
            Assert.That(flop.IsRootedIn(CombatActionPhase.Finish), Is.True);
            Assert.That(flop.TryGetPhaseHitbox(CombatActionPhase.Finish, out _), Is.False, "Head is off the ground while rising");
            Assert.That(flop.TryGetPhaseHitbox(CombatActionPhase.Recovery, out ActionPhaseHitbox lying), Is.True);
            Assert.That(lying.Head.Center.y, Is.LessThan(_troll.Hitbox.Head.Center.y - 1f), "Head is low while lying");
            TargetsInVolumeCombatTargetingData enemies = Targeting(flop, 0);
            Assert.That(enemies.Volume.Type, Is.EqualTo(CombatHitShapeType.Capsule));
            Assert.That(enemies.Volume.Radius, Is.EqualTo(4f));
            AssertBlow(flop, 0, 25f, 16f);
        }

        [TestCase(CombatContentIds.Actions.Creatures.TROLL_TORNADO, 90, 6)]
        [TestCase(CombatContentIds.Actions.Creatures.TROLL_LONG_TORNADO, 180, 12)]
        public void Tornado_HitsAroundEveryHalfSecondWhileItSpins(ushort actionId, int spinTicks, int waves)
        {
            CombatActionDefinition tornado = _contentFinder.FindAction(actionId);
            bool isLongTornado = actionId == CombatContentIds.Actions.Creatures.TROLL_LONG_TORNADO;

            Assert.That(tornado.WindupTicks, Is.EqualTo(60));
            Assert.That(tornado.ActiveTicks, Is.EqualTo(spinTicks));
            Assert.That(tornado.IsUnparryable, Is.EqualTo(isLongTornado), "Short tornado can be parried; long tornado cannot");
            Assert.That(tornado.ChasesIn(CombatActionPhase.Active), Is.True);
            Assert.That(tornado.ChaseSpeedShare, Is.EqualTo(CHASE_SPEED_SHARE).Within(TOLERANCE));
            Assert.That(tornado.SpinsIn(CombatActionPhase.Active), Is.True);
            Assert.That(tornado.SpinDegreesPerSecond, Is.EqualTo(SPIN_DEGREES_PER_SECOND));
            List<int> enemyWaves = new List<int>();

            for (int index = 0; index < tornado.Instructions.Count; index++)
            {
                ActionInstructionData instruction = tornado.Instructions[index];
                bool isEnemyWave = instruction.Targeting is TargetsInVolumeCombatTargetingData volume && volume.Side == CombatTargetSide.Enemies;

                if (isEnemyWave == false)
                    continue;

                PhaseDelayActionTriggerData trigger = (PhaseDelayActionTriggerData)instruction.Trigger;
                Assert.That(trigger.Phase, Is.EqualTo(ActionTriggerPhase.Active));
                enemyWaves.Add(trigger.DelayTicks);
                AssertBlow(tornado, index, 8f, 10f);
            }

            Assert.That(enemyWaves.Count, Is.EqualTo(waves), "Each wave has its own instruction and hits each target once");

            for (int wave = 0; wave < waves; wave++)
                Assert.That(enemyWaves[wave], Is.EqualTo(wave * WAVE_TICKS));
        }

        [Test]
        public void ShortTornado_BrakesOnOneLegWithTheHeadLow_TheLongOneFallsIntoTheStagger()
        {
            CombatActionDefinition brake = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_TORNADO);
            CombatActionDefinition fall = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_LONG_TORNADO);

            Assert.That(brake.RecoveryTicks, Is.EqualTo(BRAKE_TICKS), "Hops on one leg for two seconds");
            Assert.That(brake.SlowsSpinIn(CombatActionPhase.Recovery), Is.True, "And spinning gradually slows");
            Assert.That(fall.SlowsSpinIn(CombatActionPhase.Recovery), Is.False);
            Assert.That(brake.IsRootedIn(CombatActionPhase.Recovery), Is.True);
            Assert.That(brake.IsRootedIn(CombatActionPhase.Finish), Is.True);
            Assert.That(brake.TryGetPhaseHitbox(CombatActionPhase.Recovery, out ActionPhaseHitbox braking), Is.True);
            Assert.That(braking.Head.Center.y, Is.LessThan(_troll.Hitbox.Head.Center.y - 1f));

            ActionInstructionData last = fall.Instructions[fall.Instructions.Count - 1];
            PhaseDelayActionTriggerData trigger = (PhaseDelayActionTriggerData)last.Trigger;
            Assert.That(trigger.Phase, Is.EqualTo(ActionTriggerPhase.Active), "Falls after spinning");
            Assert.That(trigger.DelayTicks, Is.EqualTo(fall.ActiveTicks - 1), "On the last spin tick: the last tick of the last phase emits no instructions");
            Assert.That(last.Targeting, Is.InstanceOf<SelfCombatTargetingData>());
            Assert.That(((StaggerCombatEffectData)last.Effects[0]).DurationTicks, Is.EqualTo(WINDOW_STAGGER_TICKS), "Same stagger as interruption");
        }

        [Test]
        public void BellyFlop_LeapsAheadOnItsCourse_AndLandsForTheBlow()
        {
            using (MobTestScene scene = new MobTestScene(SCENE_SEED, usesProjectCombat: true))
            {
                float ground = MobTestScene.GROUND;
                float3 start = new float3(0.5f, ground, 0.5f);
                GameEntity troll = scene.SpawnTroll(start, 0f);
                scene.RunTicks(SETTLE_TICKS);
                CombatActionDefinition flop = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_BELLY_FLOP);
                Assert.That(_mobAttackStarter.TryStart(troll, flop, scene.Tick, 0f), Is.True);
                float highest = ground;

                for (int tick = 0; tick < flop.WindupTicks + SETTLE_TICKS && IsBeforeTheBlow(troll, scene.Tick); tick++)
                {
                    scene.RunTicks(1);
                    highest = math.max(highest, troll.position.Value.y);
                }

                float3 landing = troll.position.Value;
                Assert.That(highest - ground, Is.EqualTo(LEAP_HEIGHT).Within(LEAP_HEIGHT_TOLERANCE), "Jumps to its own height");
                Assert.That(troll.isGrounded, Is.True, "Already grounded at impact");
                Assert.That(landing.z - start.z, Is.InRange(LEAP_DISTANCE - LEAP_HEIGHT_TOLERANCE, LEAP_DISTANCE + LANDING_SLIDE), "And ahead by the leap distance");
                Assert.That(math.abs(landing.x - start.x), Is.LessThan(LEAP_HEIGHT_TOLERANCE), "Along the strike course");

                scene.RunTicks(flop.RecoveryTicks);
                Assert.That(troll.position.Value.z - landing.z, Is.LessThan(LANDING_SLIDE), "Does not slide far while lying");
            }
        }

        [Test]
        public void BellyFlop_FlightShare_IsZeroUntilTheLaunch_AndFullAtTheBlow()
        {
            CombatActionDefinition flop = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_BELLY_FLOP);
            float gravity = _contentFinder.LoadGameplayAssets().MovementSettings.Gravity;
            uint launch = _actionLeap.LaunchTickOf(START_TICK, flop, gravity);
            uint blow = START_TICK + (uint)flop.WindupTicks;

            Assert.That(launch, Is.EqualTo(blow - (uint)_actionLeap.AirTicksOf(flop.LeapHeight, gravity)), "Takeoff precedes impact by flight time");
            Assert.That(_actionLeap.FlightShareAt(START_TICK, flop, gravity, START_TICK), Is.Zero);
            Assert.That(
                _actionLeap.FlightShareAt(START_TICK, flop, gravity, launch), Is.Zero, "Before takeoff the marker is ahead by the full leap distance");
            Assert.That(_actionLeap.FlightShareAt(START_TICK, flop, gravity, blow), Is.EqualTo(1f), "Body is over the marker at impact");
        }

        private bool IsBeforeTheBlow(GameEntity troll, uint tick)
        {
            CombatActionState action = troll.combatActionState.Value;

            return (CombatActionPhase)action.PhaseIndex == CombatActionPhase.Windup || tick < action.PhaseStartedAtTick;
        }

        [Test]
        public void BellyFlop_HurtsThePlayer_AndTossesTheGoblinWithoutHarm()
        {
            using (MobTestScene scene = new MobTestScene(SCENE_SEED, usesProjectCombat: true))
            {
                float ground = MobTestScene.GROUND;
                GameEntity troll = scene.SpawnTroll(new float3(0.5f, ground, 0.5f), 0f);
                GameEntity goblin = scene.SpawnGoblin(new float3(3.5f, ground, 4.5f), 0f);
                scene.RunTicks(SETTLE_TICKS);
                CombatActionDefinition flop = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_BELLY_FLOP);
                Assert.That(_mobAttackStarter.TryStart(troll, flop, scene.Tick, 0f), Is.True);
                float goblinHealth = goblin.health.Current;
                scene.RunTicks(flop.WindupTicks - 1);
                float3 blow = troll.position.Value;
                float blowDistance = math.distance(goblin.position.Value, blow);
                GameEntity player = scene.SpawnPlayer(new float3(0.5f, ground, 8f));
                bool wasGoblinStaggered = false;

                for (int tick = 0; tick < flop.ActiveTicks + 2; tick++)
                {
                    scene.RunTicks(1);
                    wasGoblinStaggered |= _characterCapabilityRules.IsStaggered(goblin.combatActionState.Value);
                }

                Assert.That(player.health.Current, Is.EqualTo(PLAYER_HEALTH - FLOP_DAMAGE).Within(TOLERANCE), "Enemy takes belly flop damage");
                Assert.That(goblin.health.Current, Is.EqualTo(goblinHealth), "Ally takes no damage");
                Assert.That(wasGoblinStaggered, Is.True, "Interrupts the ally");
                Assert.That(math.distance(goblin.position.Value, blow), Is.GreaterThan(blowDistance), "And pushes away from impact");
            }
        }

        [Test]
        public void LongTornado_EndsInTheLongStagger_InTheWholeTick()
        {
            using (MobTestScene scene = new MobTestScene(SCENE_SEED, usesProjectCombat: true))
            {
                float ground = MobTestScene.GROUND;
                GameEntity troll = scene.SpawnTroll(new float3(0.5f, ground, 0.5f), 0f);
                scene.SpawnDurablePlayer(new float3(0.5f, ground, 6.5f));
                scene.RunTicks(SETTLE_TICKS);
                CombatActionDefinition tornado = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_LONG_TORNADO);
                Assert.That(_mobAttackStarter.TryStart(troll, tornado, scene.Tick, 0f), Is.True);
                int spinTicks = tornado.WindupTicks + tornado.ActiveTicks + tornado.RecoveryTicks;
                bool wasStaggered = false;

                for (int tick = 0; tick < spinTicks + SETTLE_TICKS; tick++)
                {
                    scene.RunTicks(1);
                    wasStaggered |= _characterCapabilityRules.IsStaggered(troll.combatActionState.Value);
                }

                Assert.That(wasStaggered, Is.True, "Falls into stagger after spinning; current phase " + (CombatActionPhase)troll.combatActionState.Value.PhaseIndex);
            }
        }

        [Test]
        public void Kick_OutsideAnInterruptWindow_DoesNotInterruptTheTroll()
        {
            GameEntity troll = ReadyTroll();
            Assert.That(_mobAttackStarter.TryStart(troll, _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_SWEEP), START_TICK, 0f), Is.True);

            _game.CreateEntity().AddStaggerRequest(troll.networkId.Value, ENEMY_ID, KICK_TICKS);
            new ApplyStaggerRequestsSystem(_contexts, _catalog, staggerRulesDependency: _testComposition.Get<StaggerRules>()).Execute();

            Assert.That(_characterCapabilityRules.IsStaggered(troll.combatActionState.Value), Is.False);
            Assert.That(troll.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.CreatureAttack), "Sweep continues");
        }

        [Test]
        public void KickInAWindow_StaggersTheTrollForItsOwnLongTime_WithTheHeadLow()
        {
            CombatActionDefinition window = _combatActionDefinitionCreator.Create(WINDOW_ACTION_ID);
            window.SetWindupTicks(30);
            window.SetInterruptiblePhases(CombatActionPhaseMask.Windup);
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            catalog.ApplyDefinitionsForAuthoring(new CombatCatalogData().WithActions(window));
            GameEntity troll = ReadyTroll();
            Assert.That(_mobAttackStarter.TryStart(troll, window, START_TICK, 0f), Is.True);

            _game.CreateEntity().AddStaggerRequest(troll.networkId.Value, ENEMY_ID, KICK_TICKS);
            new ApplyStaggerRequestsSystem(_contexts, catalog, staggerRulesDependency: _testComposition.Get<StaggerRules>()).Execute();
            new ResolveMobHitboxesSystem(_contexts, _settings, _catalog, characterCapabilityRulesDependency: _characterCapabilityRules).Execute();

            CombatActionState action = troll.combatActionState.Value;
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(window);
            Assert.That(_characterCapabilityRules.IsStaggered(action), Is.True, "Kick interrupts during the window");
            Assert.That(action.PhaseEndsAtTick - START_TICK, Is.EqualTo((uint)WINDOW_STAGGER_TICKS), "And lasts longer than the kick's own stagger");
            Assert.That(troll.bodyHitbox.Value.Head.Center.y, Is.EqualTo(_troll.StaggerHitbox.Head.Center.y).Within(TOLERANCE), "Head is lowered");
        }

        [Test]
        public void ShortTornado_ParryReplyInTheSpin_KnocksTheTrollIntoTheLongStagger()
        {
            GameEntity troll = ReadyTroll();
            CombatActionDefinition tornado = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_TORNADO);
            Assert.That(_mobAttackStarter.TryStart(troll, tornado, START_TICK, 0f), Is.True);
            ApplyStaggerRequestsSystem stagger = new ApplyStaggerRequestsSystem(_contexts, _catalog, staggerRulesDependency: _testComposition.Get<StaggerRules>());

            RunActionFromCurrentTo(START_TICK + 10u);
            _game.CreateEntity().AddStaggerRequest(troll.networkId.Value, ENEMY_ID, PARRY_REPLY_TICKS);
            stagger.Execute();
            Assert.That(_characterCapabilityRules.IsStaggered(troll.combatActionState.Value), Is.False, "Cannot interrupt during windup");

            uint spinTick = START_TICK + (uint)tornado.WindupTicks + 5u;
            RunActionFromCurrentTo(spinTick);
            _game.CreateEntity().AddStaggerRequest(troll.networkId.Value, ENEMY_ID, PARRY_REPLY_TICKS);
            stagger.Execute();

            CombatActionState action = troll.combatActionState.Value;
            Assert.That(_characterCapabilityRules.IsStaggered(action), Is.True, "Parry reply interrupts tornado during spinning");
            Assert.That(action.PhaseEndsAtTick - spinTick, Is.EqualTo((uint)WINDOW_STAGGER_TICKS), "And lasts as long as a window interruption");
        }

        [Test]
        public void OwnStagger_AtTheEndOfTheLongTornado_LandsOutsideAWindow()
        {
            GameEntity troll = ReadyTroll();
            uint trollId = troll.networkId.Value;

            _game.CreateEntity().AddStaggerRequest(trollId, trollId, WINDOW_STAGGER_TICKS);
            new ApplyStaggerRequestsSystem(_contexts, _catalog, staggerRulesDependency: _testComposition.Get<StaggerRules>()).Execute();

            Assert.That(_characterCapabilityRules.IsStaggered(troll.combatActionState.Value), Is.True);
        }

        [Test]
        public void Push_MovesTheTrollByItsShare()
        {
            GameEntity troll = ReadyTroll();
            float3 direction = new float3(1f, 0f, 0f);

            _game.CreateEntity().AddKnockbackRequest(troll.networkId.Value, ENEMY_ID, direction, 20f);
            new ApplyKnockbackRequestsSystem(_contexts, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()).Execute();

            Assert.That(troll.pendingImpulse.Value.x, Is.EqualTo(20f * KNOCKBACK_SHARE).Within(TOLERANCE));
        }

        [Test]
        public void OwnFaction_IsTheGoblinNextToTheTroll_NotThePlayerOrTheTrollItself()
        {
            MobSpeciesDefinition goblin = _contentFinder.FindSpecies(MobSpeciesIds.GOBLIN_ARCHER);
            _settings.AddSpeciesForAuthoring(goblin);
            GameEntity troll = ReadyTroll();
            GameEntity archer = _factory.Create(goblin, new MobSpawn(_feet + new float3(2f, 0f, 0f), 0f));
            GameEntity player = CreateEnemy(_feet + new float3(-2f, 0f, 0f));

            Assert.That(
                _teamRelation.Matches(troll, archer, CombatTargetSide.SameFaction), Is.True, "Circular attack scatters the goblin");
            Assert.That(_teamRelation.Matches(troll, archer, CombatTargetSide.Enemies), Is.False, "But deals no damage to it");
            Assert.That(_teamRelation.Matches(troll, player, CombatTargetSide.SameFaction), Is.False);
            Assert.That(_teamRelation.Matches(troll, troll, CombatTargetSide.SameFaction), Is.False);
        }

        [Test]
        public void Tornado_SpinsAndWalksAfterTheEnemyOnlyWhileItSpins()
        {
            GameEntity troll = ReadyTroll();
            GameEntity enemy = CreateEnemy(_feet + new float3(0f, 0f, 6f));
            troll.AddMobTarget(ENEMY_ID, enemy.position.Value, START_TICK, false);
            troll.AddMobSight(ENEMY_ID, enemy.position.Value);
            CombatActionDefinition tornado = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_TORNADO);
            Assert.That(_mobAttackStarter.TryStart(troll, tornado, START_TICK, 0f), Is.True);
            MobSituationReader reader = new MobSituationReader(_game, _settings, new WorldSeed(),
                bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>(),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobAttackStarterDependency: _mobAttackStarter,
                packAttackPermissionRulesDependency: _testComposition.Get<PackAttackPermissionRules>(),
                combatHitQuery: _combatHitQuery,
                strikeVolumeFinder: _strikeVolumeFinder,
                capabilities: _characterCapabilityRules,
                grabActionFinderDependency: new GrabActionFinder(),
                movementStep: _movementStep
            );

            Assert.That(reader.Read(troll, _troll, START_TICK + 1u).ChaseSpeedShare, Is.Zero, "Spins up in place");

            uint spinTick = START_TICK + (uint)tornado.WindupTicks;
            RunActionTo(troll, spinTick);
            float yawBefore = _movementStep.YawOf(troll.rotation.Value);
            RotateTowardsMoveDirectionSystem rotate = new RotateTowardsMoveDirectionSystem(_contexts, _contentFinder.LoadGameplayAssets().MovementSettings, _catalog,
                mobTurnRulesDependency: _testComposition.Get<MobTurnRules>(),
                movementStepDependency: _movementStep,
                wallFinderDependency: _testComposition.Get<WallFinder>(),
                grabActionFinderDependency: new GrabActionFinder()
            );
            rotate.Execute();

            float turned = math.degrees(math.abs(_movementStep.YawOf(troll.rotation.Value) - yawBefore));
            Assert.That(turned, Is.EqualTo(math.abs(SPIN_DEGREES_PER_SECOND) * SimulationTime.TICK_DELTA).Within(0.01f), "Spins");
            Assert.That(reader.Read(troll, _troll, spinTick).ChaseSpeedShare, Is.EqualTo(CHASE_SPEED_SHARE).Within(TOLERANCE), "And follows the enemy");
        }

        [Test]
        public void ShortTornado_BrakeSlowsTheSpinEvenlyToAStop()
        {
            GameEntity troll = ReadyTroll();
            CombatActionDefinition tornado = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_TORNADO);
            Assert.That(_mobAttackStarter.TryStart(troll, tornado, START_TICK, 0f), Is.True);
            uint brakeStart = START_TICK + (uint)(tornado.WindupTicks + tornado.ActiveTicks);
            RotateTowardsMoveDirectionSystem rotate = new RotateTowardsMoveDirectionSystem(_contexts, _contentFinder.LoadGameplayAssets().MovementSettings, _catalog,
                mobTurnRulesDependency: _testComposition.Get<MobTurnRules>(),
                movementStepDependency: _movementStep,
                wallFinderDependency: _testComposition.Get<WallFinder>(),
                grabActionFinderDependency: new GrabActionFinder()
            );
            float fullTurn = math.abs(SPIN_DEGREES_PER_SECOND) * SimulationTime.TICK_DELTA;

            float first = MeasureTurnAt(troll, rotate, brakeStart);
            float middle = MeasureTurnAt(troll, rotate, brakeStart + (uint)(BRAKE_TICKS / 2));
            float last = MeasureTurnAt(troll, rotate, brakeStart + (uint)(BRAKE_TICKS - 1));

            Assert.That(first, Is.EqualTo(fullTurn).Within(0.01f), "Braking starts at full speed");
            Assert.That(middle, Is.EqualTo(fullTurn * 0.5f).Within(fullTurn * 0.05f), "Half speed by the midpoint");
            Assert.That(last, Is.LessThan(fullTurn * 0.05f), "Nearly stationary by the end");
        }

        [Test]
        public void Troll_OnALedge_ComesDownToAnEnemyBelow_InsteadOfSwingingAtTheAir()
        {
            using (MobTestScene scene = new MobTestScene(SCENE_SEED, usesProjectCombat: true))
            {
                int ground = MobTestScene.GROUND;
                scene.World.PlaceBlocksInBox(new int3(0, ground, -10), new int3(20, ground + 1, 10), BlockType.Stone);
                GameEntity troll = scene.SpawnTroll(new float3(8.5f, ground + 2, 0.5f), -90f);
                scene.SpawnDurablePlayer(new float3(-2.5f, ground, 0.5f));
                float lowest = float.MaxValue;

                for (int tick = 0; tick < LEDGE_TICKS; tick++)
                {
                    scene.RunTicks(1);
                    lowest = math.min(lowest, troll.position.Value.y);
                }

                Assert.That(lowest, Is.LessThan(ground + 0.5f), "Troll descended toward the enemy; current " + troll.position.Value + ", " + scene.StateNameOf(troll));
            }
        }

        [Test]
        public void AttackActivity_InTheSpin_GoesAfterTheEnemyAtTheChaseSpeed()
        {
            MobSituation situation = new MobSituation
            {
                HasTarget = true,
                SeesTarget = true,
                TargetPosition = new float3(0f, 0f, 6f),
                ChaseSpeedShare = CHASE_SPEED_SHARE,
                IsActing = true
            };
            MobDecision decision = default(MobDecision);
            new AttackActivityData(1f).Act(situation, ref decision);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.SpeedShare, Is.EqualTo(CHASE_SPEED_SHARE).Within(TOLERANCE));
            Assert.That(decision.LooksWhileMoving, Is.True, "Body rotation does not reduce speed while spinning");
        }

        [TestCase(0b11001u, true)]
        [TestCase(0b11011u, false)]
        public void AttackActivity_ClosesIn_WhenNoReadyAttackFitsTheDistance(uint readyAttacks, bool closesIn)
        {
            MobSituation situation = new MobSituation
            {
                HasTarget = true,
                SeesTarget = true,
                Position = float3.zero,
                TargetPosition = new float3(0f, 0f, 2f),
                Attacks = _troll.Attacks,
                ReadyAttacks = readyAttacks,
                CanStartAttack = true,
                HasAttackPermission = true,
                AttackReach = _troll.AttackReach
            };
            MobDecision decision = default(MobDecision);
            new AttackActivityData(1f).Act(situation, ref decision);

            Assert.That(decision.Move == MobMoveOrder.GoTo, Is.EqualTo(closesIn));
            Assert.That(decision.WantsAttack, Is.EqualTo(closesIn == false), "Strikes when sweep is ready");
        }

        private void AssertRow(int index, string action, float minDistance, float maxDistance, int weight, int cooldownTicks)
        {
            MobAttackOption row = _troll.Attacks[index];

            Assert.That(row.Action.name, Is.EqualTo(action));
            Assert.That(_catalog.Definitions.ActionById(row.Action.Id), Is.SameAs(row.Action), action + " in the combat catalog");
            Assert.That(row.MinDistance, Is.EqualTo(minDistance).Within(TOLERANCE), action);
            Assert.That(row.MaxDistance, Is.EqualTo(maxDistance).Within(TOLERANCE), action);
            Assert.That(row.Weight, Is.EqualTo(weight), action);
            Assert.That(row.CooldownTicks, Is.EqualTo(cooldownTicks), action);
        }

        private void AssertPhases(CombatActionDefinition action, int windup, int active, int recovery)
        {
            Assert.That(action.WindupTicks, Is.EqualTo(windup));
            Assert.That(action.ActiveTicks, Is.EqualTo(active));
            Assert.That(action.RecoveryTicks, Is.EqualTo(recovery));
        }

        private void AssertBlow(CombatActionDefinition action, int enemyIndex, float damage, float force)
        {
            ActionInstructionData enemies = action.Instructions[enemyIndex];
            ActionInstructionData own = action.Instructions[enemyIndex + 1];
            DamageCombatEffectData hit = (DamageCombatEffectData)enemies.Effects[0];
            KnockbackCombatEffectData push = (KnockbackCombatEffectData)enemies.Effects[1];
            TargetsInVolumeCombatTargetingData ownTargeting = (TargetsInVolumeCombatTargetingData)own.Targeting;

            Assert.That(hit.Amount, Is.EqualTo(damage));
            Assert.That(push.Force, Is.EqualTo(force));
            Assert.That(ownTargeting.Side, Is.EqualTo(CombatTargetSide.SameFaction));
            Assert.That(own.Trigger is PhaseDelayActionTriggerData ownTrigger && ownTrigger.DelayTicks == ((PhaseDelayActionTriggerData)enemies.Trigger).DelayTicks, Is.True);
            Assert.That(own.Effects.Count, Is.EqualTo(2));
            Assert.That(((KnockbackCombatEffectData)own.Effects[0]).Force, Is.EqualTo(force));
            Assert.That(own.Effects[1], Is.InstanceOf<StaggerCombatEffectData>());
        }

        private TargetsInVolumeCombatTargetingData Targeting(CombatActionDefinition action, int index)
        {
            return (TargetsInVolumeCombatTargetingData)action.Instructions[index].Targeting;
        }

        private float MeasureTurnAt(GameEntity troll, RotateTowardsMoveDirectionSystem rotate, uint tick)
        {
            RunActionFromCurrentTo(tick);
            float before = _movementStep.YawOf(troll.rotation.Value);
            rotate.Execute();
            float after = _movementStep.YawOf(troll.rotation.Value);
            float turned = math.degrees(math.abs(after - before));

            return turned > 180f ? 360f - turned : turned;
        }

        private void RunActionFromCurrentTo(uint endTick)
        {
            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                characterCapabilityRulesDependency: _characterCapabilityRules,
                windupTrackingDependency: _testComposition.Get<WindupTracking>()
            );
            AdvanceMobActionsSystem advance = new AdvanceMobActionsSystem(_contexts, _catalog, _settings,
                characterCapabilityRulesDependency: _characterCapabilityRules,
                combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                movementStepDependency: _movementStep,
                windupTrackingDependency: _testComposition.Get<WindupTracking>(),
                bodyHitboxFinder: _bodyHitboxFinder,
                combatHitQuery: _combatHitQuery,
                strikeVolumeFinder: _strikeVolumeFinder,
                actionEventRules: _actionEventRules,
                actionEventRecorder: _actionEventRecorder
            );

            for (uint tick = (uint)_game.simulationTick.Value + 1u; tick <= endTick; tick++)
            {
                _game.ReplaceSimulationTick((int)tick);
                capabilities.Execute();
                advance.Execute();
            }
        }

        private void RunActionTo(GameEntity troll, uint endTick)
        {
            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                characterCapabilityRulesDependency: _characterCapabilityRules,
                windupTrackingDependency: _testComposition.Get<WindupTracking>()
            );
            AdvanceMobActionsSystem advance = new AdvanceMobActionsSystem(_contexts, _catalog, _settings,
                characterCapabilityRulesDependency: _characterCapabilityRules,
                combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                movementStepDependency: _movementStep,
                windupTrackingDependency: _testComposition.Get<WindupTracking>(),
                bodyHitboxFinder: _bodyHitboxFinder,
                combatHitQuery: _combatHitQuery,
                strikeVolumeFinder: _strikeVolumeFinder,
                actionEventRules: _actionEventRules,
                actionEventRecorder: _actionEventRecorder
            );

            for (uint tick = START_TICK + 1u; tick <= endTick; tick++)
            {
                _game.ReplaceSimulationTick((int)tick);
                capabilities.Execute();
                advance.Execute();
            }
        }

        private GameEntity ReadyTroll()
        {
            GameEntity troll = _factory.Create(_troll, new MobSpawn(_feet, 0f));
            troll.isGrounded = true;
            new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                characterCapabilityRulesDependency: _characterCapabilityRules,
                windupTrackingDependency: _testComposition.Get<WindupTracking>()
            ).Execute();

            return troll;
        }

        private GameEntity CreateEnemy(float3 feet)
        {
            GameEntity enemy = _game.CreateEntity();
            enemy.AddNetworkId(ENEMY_ID);
            enemy.AddPosition(feet);
            enemy.isPlayer = true;

            return enemy;
        }
    }
}
