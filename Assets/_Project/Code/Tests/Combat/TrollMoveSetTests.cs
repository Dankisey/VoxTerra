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
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Ближний набор тролля: размах, плюх, два торнадо, прерывание только в окнах, доля толчка и свои под ударом.</summary>
    [TestFixture]
    public sealed class TrollMoveSetTests
    {
        private const string TROLL_PATH = "Assets/_Project/Settings/Mobs/Species/Troll.asset";
        private const string GOBLIN_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const string CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string MOVEMENT_PATH = "Assets/_Project/Settings/Movement/MovementSettings.asset";
        private const string ACTIONS_PATH = "Assets/_Project/Settings/Combat/Actions/";
        private const string ATTACK_STATE = "Attack";
        private const uint START_TICK = 100u;
        private const uint ENEMY_ID = 900u;
        private const float TOLERANCE = 0.0001f;
        private const int KICK_TICKS = 12;
        private const int WINDOW_STAGGER_TICKS = 90;
        private const float KNOCKBACK_SHARE = 0.2f;
        private const int WAVE_TICKS = 15;
        /// <summary>Против часовой стрелки — вслед за дубиной, которую замах выводит справа налево.</summary>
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
        /// <summary>На сколько тело проезжает по земле после касания, пока гаснет толчок прыжка.</summary>
        private const float LANDING_SLIDE = 1f;
        private const float LEAP_HEIGHT_TOLERANCE = 0.2f;
        private const float SEATED_HEAD_DROP = 0.8f;

        private static readonly float3 _feet = new float3(4f, 2f, -3f);

        private Contexts _contexts;
        private GameContext _game;
        private MobSettings _settings;
        private CombatCatalog _catalog;
        private MobSpeciesDefinition _troll;
        private MobEntityFactory _factory;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _game = _contexts.game;
            _game.SetSimulationTick((int)START_TICK);
            _troll = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(TROLL_PATH);
            _catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(CATALOG_PATH);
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
            Assert.That(_troll.Attacks[6].IsOnlyFromBehaviour, Is.True, "рёв задаёт переход фазы, не случайный выбор");
            Assert.That(_troll.Attacks[3].FitsCombatPhase(1), Is.False, "короткое торнадо только до рёва");
            Assert.That(_troll.Attacks[4].FitsCombatPhase(0), Is.False, "длинное только после рёва");

            for (int index = 0; index <= 1; index++)
                Assert.That(_troll.Attacks[index].IsReachChecked, Is.True, "удары дубиной бьют, только если достают: " + _troll.Attacks[index].Action.name);

            Assert.That(_troll.Attacks[2].IsReachChecked, Is.False, "плюх прыгает к месту удара: от места старта круг цель не достаёт");
            Assert.That(_troll.Attacks[3].IsReachChecked, Is.False, "торнадо идёт к цели само");
            Assert.That(_troll.Attacks[5].IsReachChecked, Is.False, "бросок своего летит дугой за пределы любого удара");
            Assert.That(Action("TrollOverheadStrike").IsUnparryable, Is.True, "из ближнего набора парируются только размах и короткое торнадо");
            Assert.That(_troll.KnockbackShare, Is.EqualTo(KNOCKBACK_SHARE).Within(TOLERANCE));
            Assert.That(_troll.IsStaggeredOnlyInWindows, Is.True);
            Assert.That(_troll.WindowStaggerTicks, Is.EqualTo(WINDOW_STAGGER_TICKS));
            Assert.That(_troll.HasStaggerHitbox, Is.True);
            Assert.That(_troll.StaggerHitbox.Head.Center.y, Is.LessThan(_troll.Hitbox.Head.Center.y - SEATED_HEAD_DROP), "оглушённый, он сидит, откинувшись: голова ниже");
            Assert.That(_troll.StaggerHitbox.Head.Center.z, Is.LessThan(0f), "и позади тела");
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
                    Assert.That(entry, Is.GreaterThan(farthestStart), "в бой со стороны " + state.Name + " он входит ближе начала какой-то строки — она не выпадет на подходе");
                }
            }

            Assert.That(attackEntries, Is.GreaterThan(0), "граф не входит в бой по дистанции");
        }

        [Test]
        public void Sweep_IsAParryableArcAhead_FollowingTheTargetUntilTheCourseLocks()
        {
            CombatActionDefinition sweep = Action("TrollSweep");

            AssertPhases(sweep, 36, 4, 24);
            Assert.That(sweep.TracksTargetInWindup, Is.True);
            Assert.That(sweep.CourseLockTicks, Is.EqualTo(9));
            Assert.That(sweep.IsUnparryable, Is.False, "размах парируется");
            TargetsInVolumeCombatTargetingData enemies = Targeting(sweep, 0);
            Assert.That(enemies.Volume.Type, Is.EqualTo(CombatHitShapeType.YawSector));
            Assert.That(enemies.Volume.Radius, Is.EqualTo(6.75f), "дубина в полтора раза длиннее — и дуга с ней");
            Assert.That(enemies.Volume.HalfAngleDegrees * 2f, Is.EqualTo(160f));
            AssertBlow(sweep, 0, 20f, 14f);
        }

        [Test]
        public void BellyFlop_IsAnUnparryableCircle_LeapingAheadOnTheLockedCourse_AndLyingHeadLow()
        {
            CombatActionDefinition flop = Action("TrollBellyFlop");
            MovementSettings movement = AssetDatabase.LoadAssetAtPath<MovementSettings>(MOVEMENT_PATH);

            AssertPhases(flop, 45, 2, 40);
            Assert.That(flop.FinishTicks, Is.EqualTo(20), "две секунды лежит в отходе и встаёт в фиксации");
            Assert.That(flop.IsUnparryable, Is.True);
            Assert.That(flop.HasLeap, Is.True);
            Assert.That(flop.LeapDistance, Is.EqualTo(LEAP_DISTANCE));
            Assert.That(flop.LeapHeight, Is.EqualTo(LEAP_HEIGHT));
            Assert.That(flop.IsRootedIn(CombatActionPhase.Windup), Is.False, "в замахе доворачивается за целью");
            Assert.That(flop.TracksTargetInWindup, Is.True);
            Assert.That(flop.CourseLockTicks, Is.EqualTo(ActionLeap.AirTicksOf(flop.LeapHeight, movement.Gravity)), "курс замирает к отрыву: метка и полёт смотрят туда же");
            Assert.That(flop.IsRootedIn(CombatActionPhase.Active), Is.True);
            Assert.That(flop.IsRootedIn(CombatActionPhase.Recovery), Is.True);
            Assert.That(flop.IsRootedIn(CombatActionPhase.Finish), Is.True);
            Assert.That(flop.TryGetPhaseHitbox(CombatActionPhase.Finish, out _), Is.False, "вставая, голова уже не у земли");
            Assert.That(flop.TryGetPhaseHitbox(CombatActionPhase.Recovery, out ActionPhaseHitbox lying), Is.True);
            Assert.That(lying.Head.Center.y, Is.LessThan(_troll.Hitbox.Head.Center.y - 1f), "лёжа голова низко");
            TargetsInVolumeCombatTargetingData enemies = Targeting(flop, 0);
            Assert.That(enemies.Volume.Type, Is.EqualTo(CombatHitShapeType.Capsule));
            Assert.That(enemies.Volume.Radius, Is.EqualTo(4f));
            AssertBlow(flop, 0, 25f, 16f);
        }

        [TestCase("TrollTornado", 90, 6)]
        [TestCase("TrollLongTornado", 180, 12)]
        public void Tornado_HitsAroundEveryHalfSecondWhileItSpins(string name, int spinTicks, int waves)
        {
            CombatActionDefinition tornado = Action(name);

            Assert.That(tornado.WindupTicks, Is.EqualTo(60));
            Assert.That(tornado.ActiveTicks, Is.EqualTo(spinTicks));
            Assert.That(tornado.IsUnparryable, Is.EqualTo(name == "TrollLongTornado"), "короткое торнадо парируется, длинное — нет");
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

            Assert.That(enemyWaves.Count, Is.EqualTo(waves), "каждая волна — своя инструкция: цель задевается раз за волну");

            for (int wave = 0; wave < waves; wave++)
                Assert.That(enemyWaves[wave], Is.EqualTo(wave * WAVE_TICKS));
        }

        [Test]
        public void ShortTornado_BrakesOnOneLegWithTheHeadLow_TheLongOneFallsIntoTheStagger()
        {
            CombatActionDefinition brake = Action("TrollTornado");
            CombatActionDefinition fall = Action("TrollLongTornado");

            Assert.That(brake.RecoveryTicks, Is.EqualTo(BRAKE_TICKS), "две секунды прыгает на одной ноге");
            Assert.That(brake.SlowsSpinIn(CombatActionPhase.Recovery), Is.True, "и кручение гаснет постепенно");
            Assert.That(fall.SlowsSpinIn(CombatActionPhase.Recovery), Is.False);
            Assert.That(brake.IsRootedIn(CombatActionPhase.Recovery), Is.True);
            Assert.That(brake.IsRootedIn(CombatActionPhase.Finish), Is.True);
            Assert.That(brake.TryGetPhaseHitbox(CombatActionPhase.Recovery, out ActionPhaseHitbox braking), Is.True);
            Assert.That(braking.Head.Center.y, Is.LessThan(_troll.Hitbox.Head.Center.y - 1f));

            ActionInstructionData last = fall.Instructions[fall.Instructions.Count - 1];
            PhaseDelayActionTriggerData trigger = (PhaseDelayActionTriggerData)last.Trigger;
            Assert.That(trigger.Phase, Is.EqualTo(ActionTriggerPhase.Active), "кончив крутиться, падает");
            Assert.That(trigger.DelayTicks, Is.EqualTo(fall.ActiveTicks - 1), "на последнем тике вращения: последний тик последней фазы инструкций не выпускает");
            Assert.That(last.Targeting, Is.InstanceOf<SelfCombatTargetingData>());
            Assert.That(((StaggerCombatEffectData)last.Effects[0]).DurationTicks, Is.EqualTo(WINDOW_STAGGER_TICKS), "то же оглушение, что при прерывании");
        }

        /// <remarks>Весь серверный тик: толчок в себя уносит тролля вперёд и вверх, к началу удара он уже на земле.</remarks>
        [Test]
        public void BellyFlop_LeapsAheadOnItsCourse_AndLandsForTheBlow()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                float ground = MobTestScene.GROUND;
                float3 start = new float3(0.5f, ground, 0.5f);
                GameEntity troll = scene.SpawnTroll(start, 0f);
                scene.RunTicks(SETTLE_TICKS);
                CombatActionDefinition flop = Action("TrollBellyFlop");
                Assert.That(MobAttackStarter.TryStart(troll, flop, scene.Tick, 0f), Is.True);
                float highest = ground;

                for (int tick = 0; tick < flop.WindupTicks + SETTLE_TICKS && IsBeforeTheBlow(troll, scene.Tick); tick++)
                {
                    scene.RunTicks(1);
                    highest = math.max(highest, troll.position.Value.y);
                }

                float3 landing = troll.position.Value;
                Assert.That(highest - ground, Is.EqualTo(LEAP_HEIGHT).Within(LEAP_HEIGHT_TOLERANCE), "прыгает на свою высоту");
                Assert.That(troll.isGrounded, Is.True, "к удару уже на земле");
                Assert.That(landing.z - start.z, Is.InRange(LEAP_DISTANCE - LEAP_HEIGHT_TOLERANCE, LEAP_DISTANCE + LANDING_SLIDE), "и впереди на дальность прыжка");
                Assert.That(math.abs(landing.x - start.x), Is.LessThan(LEAP_HEIGHT_TOLERANCE), "по курсу удара");

                scene.RunTicks(flop.RecoveryTicks);
                Assert.That(troll.position.Value.z - landing.z, Is.LessThan(LANDING_SLIDE), "лёжа далеко не едет");
            }
        }

        /// <remarks>По этой доле метка на земле стоит там, куда тело упадёт: впереди на остаток полёта.</remarks>
        [Test]
        public void BellyFlop_FlightShare_IsZeroUntilTheLaunch_AndFullAtTheBlow()
        {
            CombatActionDefinition flop = Action("TrollBellyFlop");
            float gravity = AssetDatabase.LoadAssetAtPath<MovementSettings>(MOVEMENT_PATH).Gravity;
            uint launch = ActionLeap.LaunchTickOf(START_TICK, flop, gravity);
            uint blow = START_TICK + (uint)flop.WindupTicks;

            Assert.That(launch, Is.EqualTo(blow - (uint)ActionLeap.AirTicksOf(flop.LeapHeight, gravity)), "отрыв — за время полёта до удара");
            Assert.That(ActionLeap.FlightShareAt(START_TICK, flop, gravity, START_TICK), Is.Zero);
            Assert.That(ActionLeap.FlightShareAt(START_TICK, flop, gravity, launch), Is.Zero, "до отрыва метка впереди на весь прыжок");
            Assert.That(ActionLeap.FlightShareAt(START_TICK, flop, gravity, blow), Is.EqualTo(1f), "к удару тело над меткой");
        }

        private static bool IsBeforeTheBlow(GameEntity troll, uint tick)
        {
            CombatActionState action = troll.combatActionState.Value;

            return (CombatActionPhase)action.PhaseIndex == CombatActionPhase.Windup || tick < action.PhaseStartedAtTick;
        }

        /// <remarks>
        /// Весь серверный тик: плюх бьёт врага, а гоблина своей фракции рядом только отбрасывает и прерывает.
        /// Враг появляется к самому удару: увидев его раньше, лучник отбежал бы из круга. Оба стоят у места
        /// приземления, а не у места прыжка.
        /// </remarks>
        [Test]
        public void BellyFlop_HurtsThePlayer_AndTossesTheGoblinWithoutHarm()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                float ground = MobTestScene.GROUND;
                GameEntity troll = scene.SpawnTroll(new float3(0.5f, ground, 0.5f), 0f);
                GameEntity goblin = scene.SpawnGoblin(new float3(3.5f, ground, 4.5f), 0f);
                scene.RunTicks(SETTLE_TICKS);
                CombatActionDefinition flop = Action("TrollBellyFlop");
                Assert.That(MobAttackStarter.TryStart(troll, flop, scene.Tick, 0f), Is.True);
                float goblinHealth = goblin.health.Current;
                scene.RunTicks(flop.WindupTicks - 1);
                float3 blow = troll.position.Value;
                float blowDistance = math.distance(goblin.position.Value, blow);
                GameEntity player = scene.SpawnPlayer(new float3(0.5f, ground, 8f));
                bool wasGoblinStaggered = false;

                for (int tick = 0; tick < flop.ActiveTicks + 2; tick++)
                {
                    scene.RunTicks(1);
                    wasGoblinStaggered |= CombatActionStateMachine.IsStaggered(goblin.combatActionState.Value);
                }

                Assert.That(player.health.Current, Is.EqualTo(PLAYER_HEALTH - FLOP_DAMAGE).Within(TOLERANCE), "врагу — урон плюха");
                Assert.That(goblin.health.Current, Is.EqualTo(goblinHealth), "своему — без урона");
                Assert.That(wasGoblinStaggered, Is.True, "своего прерывает");
                Assert.That(math.distance(goblin.position.Value, blow), Is.GreaterThan(blowDistance), "и отбрасывает от места удара");
            }
        }

        /// <remarks>Весь серверный тик: кончив крутиться, длинное торнадо роняет тролля в долгое оглушение.</remarks>
        [Test]
        public void LongTornado_EndsInTheLongStagger_InTheWholeTick()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                float ground = MobTestScene.GROUND;
                GameEntity troll = scene.SpawnTroll(new float3(0.5f, ground, 0.5f), 0f);
                scene.SpawnDurablePlayer(new float3(0.5f, ground, 6.5f));
                scene.RunTicks(SETTLE_TICKS);
                CombatActionDefinition tornado = Action("TrollLongTornado");
                Assert.That(MobAttackStarter.TryStart(troll, tornado, scene.Tick, 0f), Is.True);
                int spinTicks = tornado.WindupTicks + tornado.ActiveTicks + tornado.RecoveryTicks;
                bool wasStaggered = false;

                for (int tick = 0; tick < spinTicks + SETTLE_TICKS; tick++)
                {
                    scene.RunTicks(1);
                    wasStaggered |= CombatActionStateMachine.IsStaggered(troll.combatActionState.Value);
                }

                Assert.That(wasStaggered, Is.True, "кончив крутиться, падает в оглушение; фаза сейчас " + (CombatActionPhase)troll.combatActionState.Value.PhaseIndex);
            }
        }

        [Test]
        public void Kick_OutsideAnInterruptWindow_DoesNotInterruptTheTroll()
        {
            GameEntity troll = ReadyTroll();
            Assert.That(MobAttackStarter.TryStart(troll, Action("TrollSweep"), START_TICK, 0f), Is.True);

            _game.CreateEntity().AddStaggerRequest(troll.networkId.Value, ENEMY_ID, KICK_TICKS);
            new ApplyStaggerRequestsSystem(_contexts, _catalog).Execute();

            Assert.That(CombatActionStateMachine.IsStaggered(troll.combatActionState.Value), Is.False);
            Assert.That(troll.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.CreatureAttack), "размах идёт дальше");
        }

        [Test]
        public void KickInAWindow_StaggersTheTrollForItsOwnLongTime_WithTheHeadLow()
        {
            CombatActionDefinition window = CombatActionDefinition.Create(WINDOW_ACTION_ID);
            window.SetWindupTicks(30);
            window.SetInterruptiblePhases(CombatActionPhaseMask.Windup);
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            catalog.ApplyDefinitionsForAuthoring(new CombatCatalogData().WithActions(window));
            GameEntity troll = ReadyTroll();
            Assert.That(MobAttackStarter.TryStart(troll, window, START_TICK, 0f), Is.True);

            _game.CreateEntity().AddStaggerRequest(troll.networkId.Value, ENEMY_ID, KICK_TICKS);
            new ApplyStaggerRequestsSystem(_contexts, catalog).Execute();
            new ResolveMobHitboxesSystem(_contexts, _settings, _catalog).Execute();

            CombatActionState action = troll.combatActionState.Value;
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(window);
            Assert.That(CombatActionStateMachine.IsStaggered(action), Is.True, "в окне пинок прерывает");
            Assert.That(action.PhaseEndsAtTick - START_TICK, Is.EqualTo((uint)WINDOW_STAGGER_TICKS), "и держит долго, не сколько у пинка");
            Assert.That(troll.bodyHitbox.Value.Head.Center.y, Is.EqualTo(_troll.StaggerHitbox.Head.Center.y).Within(TOLERANCE), "голова опущена");
        }

        /// <remarks>Вращение короткого торнадо — окно прерывания: ответ парирования (и любой пинок) срывает его в долгое оглушение.</remarks>
        [Test]
        public void ShortTornado_ParryReplyInTheSpin_KnocksTheTrollIntoTheLongStagger()
        {
            GameEntity troll = ReadyTroll();
            CombatActionDefinition tornado = Action("TrollTornado");
            Assert.That(MobAttackStarter.TryStart(troll, tornado, START_TICK, 0f), Is.True);
            ApplyStaggerRequestsSystem stagger = new ApplyStaggerRequestsSystem(_contexts, _catalog);

            RunActionFromCurrentTo(START_TICK + 10u);
            _game.CreateEntity().AddStaggerRequest(troll.networkId.Value, ENEMY_ID, PARRY_REPLY_TICKS);
            stagger.Execute();
            Assert.That(CombatActionStateMachine.IsStaggered(troll.combatActionState.Value), Is.False, "в замахе — не сорвать");

            uint spinTick = START_TICK + (uint)tornado.WindupTicks + 5u;
            RunActionFromCurrentTo(spinTick);
            _game.CreateEntity().AddStaggerRequest(troll.networkId.Value, ENEMY_ID, PARRY_REPLY_TICKS);
            stagger.Execute();

            CombatActionState action = troll.combatActionState.Value;
            Assert.That(CombatActionStateMachine.IsStaggered(action), Is.True, "во вращении ответ парирования срывает торнадо");
            Assert.That(action.PhaseEndsAtTick - spinTick, Is.EqualTo((uint)WINDOW_STAGGER_TICKS), "и держит долго, как прерывание в окне");
        }

        [Test]
        public void OwnStagger_AtTheEndOfTheLongTornado_LandsOutsideAWindow()
        {
            GameEntity troll = ReadyTroll();
            uint trollId = troll.networkId.Value;

            _game.CreateEntity().AddStaggerRequest(trollId, trollId, WINDOW_STAGGER_TICKS);
            new ApplyStaggerRequestsSystem(_contexts, _catalog).Execute();

            Assert.That(CombatActionStateMachine.IsStaggered(troll.combatActionState.Value), Is.True);
        }

        [Test]
        public void Push_MovesTheTrollByItsShare()
        {
            GameEntity troll = ReadyTroll();
            float3 direction = new float3(1f, 0f, 0f);

            _game.CreateEntity().AddKnockbackRequest(troll.networkId.Value, ENEMY_ID, direction, 20f);
            new ApplyKnockbackRequestsSystem(_contexts).Execute();

            Assert.That(troll.pendingImpulse.Value.x, Is.EqualTo(20f * KNOCKBACK_SHARE).Within(TOLERANCE));
        }

        [Test]
        public void OwnFaction_IsTheGoblinNextToTheTroll_NotThePlayerOrTheTrollItself()
        {
            MobSpeciesDefinition goblin = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(GOBLIN_PATH);
            _settings.AddSpeciesForAuthoring(goblin);
            GameEntity troll = ReadyTroll();
            GameEntity archer = _factory.Create(goblin, MobSpawn.At(_feet + new float3(2f, 0f, 0f), 0f));
            GameEntity player = CreateEnemy(_feet + new float3(-2f, 0f, 0f));

            Assert.That(TeamRelation.Matches(troll, archer, CombatTargetSide.SameFaction), Is.True, "гоблин разлетается от круговой атаки");
            Assert.That(TeamRelation.Matches(troll, archer, CombatTargetSide.Enemies), Is.False, "но урона ему нет");
            Assert.That(TeamRelation.Matches(troll, player, CombatTargetSide.SameFaction), Is.False);
            Assert.That(TeamRelation.Matches(troll, troll, CombatTargetSide.SameFaction), Is.False);
        }

        [Test]
        public void Tornado_SpinsAndWalksAfterTheEnemyOnlyWhileItSpins()
        {
            GameEntity troll = ReadyTroll();
            GameEntity enemy = CreateEnemy(_feet + new float3(0f, 0f, 6f));
            troll.AddMobTarget(ENEMY_ID, enemy.position.Value, START_TICK, false);
            troll.AddMobSight(ENEMY_ID, enemy.position.Value);
            CombatActionDefinition tornado = Action("TrollTornado");
            Assert.That(MobAttackStarter.TryStart(troll, tornado, START_TICK, 0f), Is.True);
            MobSituationReader reader = new MobSituationReader(_game, _settings, new WorldSeed());

            Assert.That(reader.Read(troll, _troll, START_TICK + 1u).ChaseSpeedShare, Is.Zero, "раскрутка — на месте");

            uint spinTick = START_TICK + (uint)tornado.WindupTicks;
            RunActionTo(troll, spinTick);
            float yawBefore = MovementStep.YawOf(troll.rotation.Value);
            RotateTowardsMoveDirectionSystem rotate = new RotateTowardsMoveDirectionSystem(_contexts, AssetDatabase.LoadAssetAtPath<MovementSettings>(MOVEMENT_PATH), _catalog);
            rotate.Execute();

            float turned = math.degrees(math.abs(MovementStep.YawOf(troll.rotation.Value) - yawBefore));
            Assert.That(turned, Is.EqualTo(math.abs(SPIN_DEGREES_PER_SECOND) * SimulationTime.TICK_DELTA).Within(0.01f), "крутится");
            Assert.That(reader.Read(troll, _troll, spinTick).ChaseSpeedShare, Is.EqualTo(CHASE_SPEED_SHARE).Within(TOLERANCE), "и идёт за врагом");
        }

        [Test]
        public void ShortTornado_BrakeSlowsTheSpinEvenlyToAStop()
        {
            GameEntity troll = ReadyTroll();
            CombatActionDefinition tornado = Action("TrollTornado");
            Assert.That(MobAttackStarter.TryStart(troll, tornado, START_TICK, 0f), Is.True);
            uint brakeStart = START_TICK + (uint)(tornado.WindupTicks + tornado.ActiveTicks);
            RotateTowardsMoveDirectionSystem rotate = new RotateTowardsMoveDirectionSystem(_contexts, AssetDatabase.LoadAssetAtPath<MovementSettings>(MOVEMENT_PATH), _catalog);
            float fullTurn = math.abs(SPIN_DEGREES_PER_SECOND) * SimulationTime.TICK_DELTA;

            float first = TurnAt(troll, rotate, brakeStart);
            float middle = TurnAt(troll, rotate, brakeStart + (uint)(BRAKE_TICKS / 2));
            float last = TurnAt(troll, rotate, brakeStart + (uint)(BRAKE_TICKS - 1));

            Assert.That(first, Is.EqualTo(fullTurn).Within(0.01f), "торможение начинается с полного хода");
            Assert.That(middle, Is.EqualTo(fullTurn * 0.5f).Within(fullTurn * 0.05f), "к середине — вдвое медленнее");
            Assert.That(last, Is.LessThan(fullTurn * 0.05f), "к концу почти стоит");
        }

        /// <remarks>Весь серверный тик: враг у подножия уступа, ни один удар сверху его не достаёт — тролль спускается.</remarks>
        [Test]
        public void Troll_OnALedge_ComesDownToAnEnemyBelow_InsteadOfSwingingAtTheAir()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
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

                Assert.That(lowest, Is.LessThan(ground + 0.5f), "тролль спустился к врагу; сейчас " + troll.position.Value + ", " + scene.StateNameOf(troll));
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

            AttackActivityData.Create(1f).Act(situation, ref decision);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.SpeedShare, Is.EqualTo(CHASE_SPEED_SHARE).Within(TOLERANCE));
            Assert.That(decision.LooksWhileMoving, Is.True, "скорость не режется разворотом крутящегося тела");
        }

        /// <remarks>Размах и плюх на откате, удар сверху не берёт вплотную: тролль не стоит, а подходит вплотную.</remarks>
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

            AttackActivityData.Create(1f).Act(situation, ref decision);

            Assert.That(decision.Move == MobMoveOrder.GoTo, Is.EqualTo(closesIn));
            Assert.That(decision.WantsAttack, Is.EqualTo(closesIn == false), "с готовым размахом — бьёт");
        }

        private void AssertRow(int index, string action, float minDistance, float maxDistance, int weight, int cooldownTicks)
        {
            MobAttackOption row = _troll.Attacks[index];

            Assert.That(row.Action.name, Is.EqualTo(action));
            Assert.That(_catalog.Definitions.ActionById(row.Action.Id), Is.SameAs(row.Action), action + " в боевом каталоге");
            Assert.That(row.MinDistance, Is.EqualTo(minDistance).Within(TOLERANCE), action);
            Assert.That(row.MaxDistance, Is.EqualTo(maxDistance).Within(TOLERANCE), action);
            Assert.That(row.Weight, Is.EqualTo(weight), action);
            Assert.That(row.CooldownTicks, Is.EqualTo(cooldownTicks), action);
        }

        private static void AssertPhases(CombatActionDefinition action, int windup, int active, int recovery)
        {
            Assert.That(action.WindupTicks, Is.EqualTo(windup));
            Assert.That(action.ActiveTicks, Is.EqualTo(active));
            Assert.That(action.RecoveryTicks, Is.EqualTo(recovery));
        }

        /// <summary>Врагу — урон и толчок; своим той же волны — тот же толчок и короткое прерывание без урона.</summary>
        private static void AssertBlow(CombatActionDefinition action, int enemyIndex, float damage, float force)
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

        private static TargetsInVolumeCombatTargetingData Targeting(CombatActionDefinition action, int index)
        {
            return (TargetsInVolumeCombatTargetingData)action.Instructions[index].Targeting;
        }

        private static CombatActionDefinition Action(string name)
        {
            CombatActionDefinition action = AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(ACTIONS_PATH + name + ".asset");
            Assert.That(action, Is.Not.Null, name);

            return action;
        }

        /// <summary>Доводит действие до тика и меряет, на сколько градусов поворот повернул тролля в этот тик.</summary>
        private float TurnAt(GameEntity troll, RotateTowardsMoveDirectionSystem rotate, uint tick)
        {
            RunActionFromCurrentTo(tick);
            float before = MovementStep.YawOf(troll.rotation.Value);
            rotate.Execute();
            float after = MovementStep.YawOf(troll.rotation.Value);
            float turned = math.degrees(math.abs(after - before));

            return turned > 180f ? 360f - turned : turned;
        }

        private void RunActionFromCurrentTo(uint endTick)
        {
            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_contexts, _catalog);
            AdvanceMobActionsSystem advance = new AdvanceMobActionsSystem(_contexts, _catalog, _settings);

            for (uint tick = (uint)_game.simulationTick.Value + 1u; tick <= endTick; tick++)
            {
                _game.ReplaceSimulationTick((int)tick);
                capabilities.Execute();
                advance.Execute();
            }
        }

        private void RunActionTo(GameEntity troll, uint endTick)
        {
            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_contexts, _catalog);
            AdvanceMobActionsSystem advance = new AdvanceMobActionsSystem(_contexts, _catalog, _settings);

            for (uint tick = START_TICK + 1u; tick <= endTick; tick++)
            {
                _game.ReplaceSimulationTick((int)tick);
                capabilities.Execute();
                advance.Execute();
            }
        }

        private GameEntity ReadyTroll()
        {
            GameEntity troll = _factory.Create(_troll, MobSpawn.At(_feet, 0f));
            troll.isGrounded = true;
            new ResolveCharacterCapabilitiesSystem(_contexts, _catalog).Execute();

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
