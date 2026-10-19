using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Крупный монстр: опущенная голова в отходе удара, слабое место, полоса удара, доворот до фиксации, старт и отмена по досягаемости.</summary>
    [TestFixture]
    public sealed class TrollCombatTests
    {
        private const string TROLL_PATH = "Assets/_Project/Settings/Mobs/Species/Troll.asset";
        private const string CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string MOVEMENT_PATH = "Assets/_Project/Settings/Movement/MovementSettings.asset";
        private const string STRIKE_PATH = "Assets/_Project/Settings/Combat/Actions/TrollOverheadStrike.asset";
        private const uint START_TICK = 100u;
        private const float FULL_DAMAGE = 1f;
        private const float POINT_RADIUS = 0.01f;
        private const float WEAK_SPOT = 1.5f;
        private const float TURN_DEGREES_PER_SECOND = 150f;
        private const float TOLERANCE = 0.0001f;
        private const uint ENEMY_ID = 900u;
        private const float ENEMY_RADIUS = 0.3f;
        private const float ENEMY_HEIGHT = 1.9f;
        private const float CLOSE = 3f;
        private const float FAR = 11.5f;
        private const float LEAD_SHARE = 0.7f;
        private const int MAX_LEAD_TICKS = 15;
        private const int STRIKE_ROW = 0;
        private static readonly float3 _enemyVelocity = new float3(6f, 5f, -2f);

        /// <summary>Враг сзади слева: удар ставится курсом на врага, а не по нынешнему курсу тролля.</summary>
        private const float ENEMY_BEARING_DEGREES = 135f;
        private static readonly float3 _feet = new float3(4f, 2f, -3f);

        private Contexts _contexts;
        private GameContext _game;
        private MobSettings _settings;
        private CombatCatalog _catalog;
        private MobSpeciesDefinition _troll;
        private CombatActionDefinition _strike;
        private MobEntityFactory _factory;
        private ResolveMobHitboxesSystem _resolve;
        private RecordCombatHistorySystem _record;
        private CombatHistory _history;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _game = _contexts.game;
            _game.SetSimulationTick((int)START_TICK);
            _troll = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(TROLL_PATH);
            _catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(CATALOG_PATH);
            _strike = AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(STRIKE_PATH);
            Assert.That(_troll, Is.Not.Null);
            Assert.That(_catalog.Definitions.ActionById(_strike.Id), Is.SameAs(_strike), "удар в боевом каталоге");
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddDebugOnlySpeciesForAuthoring(_troll);
            _factory = new MobEntityFactory(_contexts, new NetworkIdAllocator(_contexts), _catalog, _settings);
            _resolve = new ResolveMobHitboxesSystem(_contexts, _settings, _catalog);
            _history = new CombatHistory();
            _record = new RecordCombatHistorySystem(_contexts, _history, _catalog);
        }

        [TearDown]
        public void TearDown()
        {
            _game.DestroyAllEntities();
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void TrollAssets_HoldTheAgreedNumbers()
        {
            Assert.That(_troll.MaxHealth, Is.EqualTo(2000f));
            Assert.That(_troll.MoveSpeed, Is.EqualTo(4f));
            Assert.That(_troll.StepHeight, Is.EqualTo(2f));
            Assert.That(_troll.CanJump, Is.False);
            Assert.That(_troll.CanSwim, Is.False);
            Assert.That(math.degrees(_troll.MaxTurnSpeed), Is.EqualTo(TURN_DEGREES_PER_SECOND).Within(TOLERANCE));
            Assert.That(_troll.Radius * 2f, Is.LessThan(3f), "тело проходит в проём шириной три блока");
            Assert.That(_troll.Height, Is.LessThan(4f), "тело проходит под потолком в четыре блока");
            Assert.That(_troll.Hitbox.HeadDamageMultiplier, Is.EqualTo(WEAK_SPOT).Within(TOLERANCE));
            Assert.That(_troll.Attacks[0].Action, Is.SameAs(_strike), "строки ближнего набора — TrollMoveSetTests");
            Assert.That(_troll.Attacks[0].IsReachChecked, Is.True, "начинает и отменяет удар по досягаемости");
            Assert.That(_troll.Attacks[0].LeadShare, Is.EqualTo(LEAD_SHARE).Within(TOLERANCE));
            Assert.That(_troll.Attacks[0].MaxLeadTicks, Is.EqualTo(MAX_LEAD_TICKS));
            Assert.That(_strike.WindupTicks, Is.EqualTo(60));
            Assert.That(_strike.ActiveTicks, Is.EqualTo(3));
            Assert.That(_strike.RecoveryTicks, Is.EqualTo(65));
            Assert.That(_strike.FinishTicks, Is.EqualTo(10));
            Assert.That(_strike.IsRootedIn(CombatActionPhase.Recovery), Is.True, "дубина застряла: стоит на месте");
            Assert.That(_strike.IsRootedIn(CombatActionPhase.Finish), Is.True);
            Assert.That(_strike.IsRootedIn(CombatActionPhase.Windup), Is.False, "в замахе доворачивается за целью");
            Assert.That(_strike.TracksTargetInWindup, Is.True);
            Assert.That(_strike.CourseLockTicks, Is.EqualTo(12));

            TargetsInVolumeCombatTargetingData targeting = (TargetsInVolumeCombatTargetingData)_strike.Instructions[0].Targeting;
            Assert.That(targeting.Volume.Type, Is.EqualTo(CombatHitShapeType.YawBox));
            Assert.That((float3)targeting.Volume.BoxSize, Is.EqualTo(new float3(1.5f, 2.5f, 7.5f)), "полоса удлинилась с дубиной");
            DamageCombatEffectData damage = (DamageCombatEffectData)_strike.Instructions[0].Effects[0];
            KnockbackCombatEffectData push = (KnockbackCombatEffectData)_strike.Instructions[0].Effects[1];
            Assert.That(damage.Amount, Is.EqualTo(30f));
            Assert.That(push.Force, Is.EqualTo(12f));
            Assert.That(push.LiftShare, Is.EqualTo(0.25f));
        }

        /// <remarks>Ход и поворот моба оба требуют <c>CanMove</c>: снятое разрешение держит тролля на месте и лицом туда же.</remarks>
        [Test]
        public void StuckClub_HoldsTheTrollInPlace_FromTheRecoveryToTheEndOfTheStrike()
        {
            GameEntity troll = _factory.Create(_troll, MobSpawn.At(_feet, 0f));
            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_contexts, _catalog);
            CombatActionState action = CombatActionStateMachine.StartedAction(CombatActionStateMachine.Idle, CombatActionId.CreatureAttack, _strike, START_TICK);
            uint recoveryTick = START_TICK + (uint)(_strike.WindupTicks + _strike.ActiveTicks);
            uint endTick = recoveryTick + (uint)(_strike.RecoveryTicks + _strike.FinishTicks);

            for (uint tick = START_TICK; tick < endTick + 2u; tick++)
            {
                _game.ReplaceSimulationTick((int)tick);
                troll.ReplaceCombatActionState(action);
                capabilities.Execute();

                CombatActionPhase phase = (CombatActionPhase)action.PhaseIndex;
                bool isStuck = phase == CombatActionPhase.Recovery || phase == CombatActionPhase.Finish;
                Assert.That(troll.isCanMove, Is.EqualTo(isStuck == false), "тик " + tick + ", фаза " + phase);

                if (isStuck)
                    Assert.That(troll.isCanTurnToLookGoal, Is.False, "застрявший не доворачивается к цели, тик " + tick);

                action = CombatActionStateMachine.AdvanceAction(action, tick, _strike);
            }
        }

        [Test]
        public void HeadIsLowered_OnlyInTheRecoveryOfTheStrike_AndHistoryKeepsTheShapeOfEachTick()
        {
            GameEntity troll = _factory.Create(_troll, MobSpawn.At(_feet, 0f));
            GameEntity mirror = new Contexts().game.CreateEntity();
            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(ReplicatedComponentCatalog.Game);
            ReplicationWriter packet = new ReplicationWriter();
            tracker.Track(troll);
            BodyHitbox rest = _troll.Hitbox;
            _strike.TryGetPhaseHitbox(CombatActionPhase.Recovery, out ActionPhaseHitbox lowered);

            troll.ReplaceCombatActionState(CombatActionStateMachine.StartedAction(CombatActionStateMachine.Idle, CombatActionId.CreatureAttack, _strike, START_TICK));
            uint activeTick = START_TICK + (uint)_strike.WindupTicks;
            uint recoveryTick = activeTick + (uint)_strike.ActiveTicks;
            uint endTick = recoveryTick + (uint)_strike.RecoveryTicks;
            CombatActionState action = troll.combatActionState.Value;
            Dictionary<uint, BodyHitbox> shapes = new Dictionary<uint, BodyHitbox>();
            BodyHitbox recordedInRecovery = default;
            BodyHitbox recordedInStrike = default;

            for (uint tick = START_TICK; tick < endTick + 2u; tick++)
            {
                _game.ReplaceSimulationTick((int)tick);
                troll.ReplaceCombatActionState(action);
                _resolve.Execute();
                _record.Execute();
                shapes[tick] = troll.bodyHitbox.Value;

                if (tick == recoveryTick)
                    recordedInRecovery = RecordedAt(tick, troll);

                if (tick == activeTick)
                    recordedInStrike = RecordedAt(tick, troll);

                action = CombatActionStateMachine.AdvanceAction(action, tick, _strike);
                packet.Clear();
                tracker.TryWriteChanges(packet);
                ReplicatedChangeApplier.Apply(packet.Written, mirror, ReplicatedComponentCatalog.Game, ReplicatedChangeApplier.NothingSkipped);
            }

            Assert.That(shapes[activeTick - 1u], Is.EqualTo(rest), "в замахе голова наверху");
            Assert.That(shapes[activeTick], Is.EqualTo(rest), "в ударе голова наверху");
            Assert.That(shapes[recoveryTick].Head, Is.EqualTo(lowered.Head), "после удара голова опущена");
            Assert.That(shapes[recoveryTick].HeadDamageMultiplier, Is.EqualTo(WEAK_SPOT).Within(TOLERANCE), "опущенная голова остаётся слабым местом");
            Assert.That(shapes[endTick - 1u].Head, Is.EqualTo(lowered.Head));
            Assert.That(shapes[endTick + 1u], Is.EqualTo(rest), "выдернув дубину, тролль поднимает голову уже в фиксации");
            Assert.That(rest.Head.Center.y - lowered.Head.Center.y, Is.EqualTo(1.5f).Within(0.1f), "голова опускается примерно на 1.5 м");

            Assert.That(recordedInRecovery, Is.EqualTo(shapes[recoveryTick]), "история хранит опущенную голову того тика");
            Assert.That(recordedInStrike, Is.EqualTo(rest));
            Assert.That(mirror.bodyHitbox.Value, Is.EqualTo(troll.bodyHitbox.Value), "зеркало получает ту же форму");
            tracker.Stop();
        }

        [Test]
        public void HeadHit_CarriesTheWeakSpotMultiplier_OnTheServerAndOnTheReplicatedMirror()
        {
            GameEntity troll = _factory.Create(_troll, MobSpawn.At(_feet, math.radians(90f)));
            GameEntity mirror = new Contexts().game.CreateEntity();
            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(ReplicatedComponentCatalog.Game);
            ReplicationWriter packet = new ReplicationWriter();
            tracker.Track(troll);
            tracker.WriteEverything(packet);
            ReplicatedChangeApplier.Apply(packet.Written, mirror, ReplicatedComponentCatalog.Game, ReplicatedChangeApplier.NothingSkipped);
            tracker.Stop();

            float3 head = troll.position.Value + math.mul(troll.rotation.Value, _troll.Hitbox.Head.Center);
            float3 belly = troll.position.Value + math.mul(troll.rotation.Value, _troll.Hitbox.Torso.Center);

            Assert.That(MultiplierOf(Point(head), troll.bodyHitbox.Value, troll), Is.EqualTo(WEAK_SPOT).Within(TOLERANCE));
            Assert.That(MultiplierOf(Point(head), mirror.bodyHitbox.Value, troll), Is.EqualTo(WEAK_SPOT).Within(TOLERANCE), "предсказание катаны читает зеркало");
            Assert.That(MultiplierOf(Point(belly), troll.bodyHitbox.Value, troll), Is.EqualTo(FULL_DAMAGE));
        }

        [Test]
        public void OrdinaryCreatures_KeepAHeadLikeTheTorso()
        {
            BodyHitbox wolf = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>("Assets/_Project/Settings/Mobs/Species/Wolf.asset").Hitbox;

            Assert.That(wolf.HeadDamageMultiplier, Is.EqualTo(FULL_DAMAGE));
            Assert.That(default(BodyHitbox).HeadDamageMultiplier, Is.EqualTo(FULL_DAMAGE), "пустая форма истории не обнуляет урон по голове");
        }

        [TestCase(0f, 1f, 3f, true)]
        [TestCase(0f, 1f, 8.1f, true)]
        [TestCase(0f, 1f, 9f, false)]
        [TestCase(1.3f, 1f, 3f, false)]
        [TestCase(-1.3f, 1f, 3f, false)]
        [TestCase(0f, 1f, -1f, false)]
        public void StrikeBox_HitsAStripAheadOfTheBody(float right, float up, float forward, bool expected)
        {
            TargetsInVolumeCombatTargetingData targeting = (TargetsInVolumeCombatTargetingData)_strike.Instructions[0].Targeting;
            float yaw = math.radians(30f);
            CombatHitShape strike = targeting.Volume.ToWorld(_feet, yaw);
            float3 targetFeet = _feet + math.mul(quaternion.RotateY(yaw), new float3(right, 0f, forward));
            List<CombatHitShape> zones = new List<CombatHitShape>();
            BodyHitbox.Standing(0.3f, 1.9f).AddZonesTo(zones, targetFeet, quaternion.RotateY(yaw), BodyHitbox.TORSO_ZONE, FULL_DAMAGE);

            Assert.That(CombatHitQuery.TryHit(strike, new HitboxPose(1u, zones), out _), Is.EqualTo(expected));
        }

        [Test]
        public void Windup_FollowsTheTargetAtTheTurnSpeedOfItsKind_ThenTheCourseLocks()
        {
            MovementSettings movement = AssetDatabase.LoadAssetAtPath<MovementSettings>(MOVEMENT_PATH);
            GameEntity troll = _factory.Create(_troll, MobSpawn.At(_feet, 0f));
            float3 enemyFeet = _feet + new float3(CLOSE, 0f, 0f);
            CreateEnemy(enemyFeet);
            troll.AddMobTarget(ENEMY_ID, enemyFeet, START_TICK, false);
            troll.AddMobLookGoal(enemyFeet, false);
            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_contexts, _catalog);
            AdvanceMobActionsSystem advance = new AdvanceMobActionsSystem(_contexts, _catalog, _settings);
            RotateTowardsMoveDirectionSystem rotate = new RotateTowardsMoveDirectionSystem(_contexts, movement, _catalog);
            troll.isGrounded = true;
            capabilities.Execute();
            Assert.That(MobAttackStarter.TryStart(troll, _strike, START_TICK, math.radians(90f)), Is.True);
            Assert.That(troll.combatActionState.Value.LockedYaw, Is.EqualTo(0f).Within(TOLERANCE), "тяжёлое тело не разворачивается рывком");

            uint lockTick = START_TICK + (uint)(_strike.WindupTicks - _strike.CourseLockTicks);
            float maxStep = math.radians(TURN_DEGREES_PER_SECOND) * SimulationTime.TICK_DELTA;
            float previousYaw = 0f;
            float yawAtLock = float.NaN;

            for (uint tick = START_TICK + 1u; tick < START_TICK + (uint)_strike.WindupTicks; tick++)
            {
                _game.ReplaceSimulationTick((int)tick);
                capabilities.Execute();
                advance.Execute();
                rotate.Execute();
                float yaw = MovementStep.YawOf(troll.rotation.Value);

                Assert.That(yaw - previousYaw, Is.LessThanOrEqualTo(maxStep + TOLERANCE), "корпус доворачивается не быстрее предела вида");
                previousYaw = yaw;

                if (tick == lockTick)
                    yawAtLock = troll.combatActionState.Value.LockedYaw;

                if (tick > lockTick)
                    Assert.That(troll.combatActionState.Value.LockedYaw, Is.EqualTo(yawAtLock).Within(TOLERANCE), "после фиксации курс удара замер");
            }

            Assert.That(yawAtLock, Is.GreaterThan(math.radians(45f)), "до фиксации курс удара шёл за целью");
            Assert.That(troll.isCanTurnToLookGoal, Is.False, "после фиксации доворот закрыт");
        }

        [TestCase(CLOSE, 0f, true)]
        [TestCase(8.3f, 0f, true)]
        [TestCase(9.1f, 0f, false)]
        [TestCase(CLOSE, -2f, false)]
        [TestCase(CLOSE, 1.2f, true)]
        public void StartReach_NeedsTheEnemyInsideTheStrikeVolume_WithASidewaysMargin(float distance, float height, bool expected)
        {
            GameEntity troll = _factory.Create(_troll, MobSpawn.At(_feet, 0f));
            GameEntity enemy = CreateEnemy(EnemyFeetAt(distance, height));

            bool isInReach = new MobStrikeReachJudge().IsInReach(troll, enemy, _strike, _settings.AttackStartMargin);

            Assert.That(isInReach, Is.EqualTo(expected));
        }

        [TestCase(9.5f, 0f, true)]
        [TestCase(10.1f, 0f, false)]
        [TestCase(CLOSE, -2f, false)]
        public void CancelReach_IsWiderThanTheStartReach(float distance, float height, bool expected)
        {
            GameEntity troll = _factory.Create(_troll, MobSpawn.At(_feet, 0f));
            GameEntity enemy = CreateEnemy(EnemyFeetAt(distance, height));

            Assert.That(_settings.AttackCancelMargin, Is.GreaterThan(_settings.AttackStartMargin));
            Assert.That(new MobStrikeReachJudge().IsInReach(troll, enemy, _strike, _settings.AttackCancelMargin), Is.EqualTo(expected));
        }

        [TestCase(CLOSE, 0f, true)]
        [TestCase(9.1f, 0f, false)]
        [TestCase(CLOSE, -2f, false)]
        public void Situation_OffersTheStrike_OnlyWithTheEnemyInReach(float distance, float height, bool expected)
        {
            GameEntity troll = ReadyTroll();
            CreateEnemy(EnemyFeetAt(distance, height));
            troll.AddMobTarget(ENEMY_ID, EnemyFeetAt(distance, height), START_TICK, false);
            MobSituationReader reader = new MobSituationReader(_game, _settings, new WorldSeed());

            MobSituation situation = reader.Read(troll, _troll, START_TICK);

            Assert.That(MobAttackChooser.IsReady(situation, STRIKE_ROW), Is.EqualTo(expected));
        }

        /// <remarks>Предел тиков держит взгляд у врага в начале долгого замаха; к удару упреждение — по оставшемуся времени.</remarks>
        [TestCase(10, MAX_LEAD_TICKS)]
        [TestCase(55, 5)]
        public void Situation_LeadsTheLookInTheWindup_ByTheEnemySpeedOverTheGround(int ticksIntoWindup, int expectedLeadTicks)
        {
            GameEntity troll = ReadyTroll();
            GameEntity enemy = CreateEnemy(EnemyFeetAt(CLOSE, 0f));
            enemy.AddVelocity(_enemyVelocity);
            troll.AddMobTarget(ENEMY_ID, enemy.position.Value, START_TICK, false);
            troll.AddMobSight(ENEMY_ID, enemy.position.Value);
            Assert.That(MobAttackStarter.TryStart(troll, _strike, START_TICK, 0f), Is.True);
            MobSituationReader reader = new MobSituationReader(_game, _settings, new WorldSeed());

            MobSituation situation = reader.Read(troll, _troll, START_TICK + (uint)ticksIntoWindup);

            float leadSeconds = expectedLeadTicks * SimulationTime.TICK_DELTA * LEAD_SHARE;
            float3 expected = new float3(_enemyVelocity.x, 0f, _enemyVelocity.z) * leadSeconds;
            Assert.That(math.distance(situation.StrikeLead, expected), Is.LessThan(TOLERANCE), "упреждение " + situation.StrikeLead);
        }

        [Test]
        public void Situation_HasNoLead_BeforeTheWindup()
        {
            GameEntity troll = ReadyTroll();
            GameEntity enemy = CreateEnemy(EnemyFeetAt(CLOSE, 0f));
            enemy.AddVelocity(_enemyVelocity);
            troll.AddMobTarget(ENEMY_ID, enemy.position.Value, START_TICK, false);
            troll.AddMobSight(ENEMY_ID, enemy.position.Value);
            MobSituationReader reader = new MobSituationReader(_game, _settings, new WorldSeed());

            MobSituation situation = reader.Read(troll, _troll, START_TICK);

            Assert.That(situation.StrikeLead, Is.EqualTo(float3.zero));
        }

        [Test]
        public void AttackActivity_LooksAtTheEnemyMovedByTheLead()
        {
            MobSituation situation = new MobSituation
            {
                HasTarget = true,
                SeesTarget = true,
                TargetPosition = new float3(0f, 0f, 3f),
                StrikeLead = new float3(1f, 0f, 0f)
            };
            MobDecision decision = default(MobDecision);

            AttackActivityData.Create(1f).Act(situation, ref decision);

            Assert.That(decision.HasLookGoal, Is.True);
            Assert.That(decision.LookGoal, Is.EqualTo(new float3(1f, 0f, 3f)));
        }

        [Test]
        public void Windup_IsCalledOff_WhenTheEnemyLeavesTheReachBeforeTheCourseLocks()
        {
            GameEntity troll = ReadyTroll();
            GameEntity enemy = CreateEnemy(EnemyFeetAt(CLOSE, 0f));
            troll.AddMobTarget(ENEMY_ID, enemy.position.Value, START_TICK, false);
            Assert.That(MobAttackStarter.TryStart(troll, _strike, START_TICK, 0f), Is.True);
            uint lockTick = START_TICK + (uint)(_strike.WindupTicks - _strike.CourseLockTicks);
            uint leaveTick = lockTick - 1u;

            RunWindup(troll, enemy, leaveTick, leaveTick + 1u);

            CombatActionState action = troll.combatActionState.Value;
            Assert.That(action.ActionId, Is.EqualTo((ushort)CombatActionId.None), "враг ушёл до фиксации — удар отменён");
            Assert.That(action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Neutral));
            Assert.That(CombatActionStateMachine.CanStartAction(action), Is.True, "после отмены тролль снова свободен");
        }

        [Test]
        public void Windup_IsCalledOff_WhenTheEnemyIsGone()
        {
            GameEntity troll = ReadyTroll();
            GameEntity enemy = CreateEnemy(EnemyFeetAt(CLOSE, 0f));
            troll.AddMobTarget(ENEMY_ID, enemy.position.Value, START_TICK, false);
            Assert.That(MobAttackStarter.TryStart(troll, _strike, START_TICK, 0f), Is.True);
            enemy.Destroy();

            RunWindup(troll, null, START_TICK, START_TICK + 2u);

            Assert.That(troll.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.None));
        }

        [TestCase(9.1f)]
        [TestCase(FAR)]
        public void Windup_KeepsGoing_WhenTheEnemyStepsBackALittleOrLeavesAfterTheCourseLocks(float leaveDistance)
        {
            GameEntity troll = ReadyTroll();
            GameEntity enemy = CreateEnemy(EnemyFeetAt(CLOSE, 0f));
            troll.AddMobTarget(ENEMY_ID, enemy.position.Value, START_TICK, false);
            Assert.That(MobAttackStarter.TryStart(troll, _strike, START_TICK, 0f), Is.True);
            uint lockTick = START_TICK + (uint)(_strike.WindupTicks - _strike.CourseLockTicks);
            bool isFarAway = leaveDistance >= FAR;
            uint leaveTick = isFarAway ? lockTick : START_TICK + 1u;
            uint activeTick = START_TICK + (uint)_strike.WindupTicks;

            RunWindup(troll, enemy, leaveTick, activeTick + 1u, leaveDistance);

            CombatActionState action = troll.combatActionState.Value;
            Assert.That(action.ActionId, Is.EqualTo((ushort)CombatActionId.CreatureAttack), "удар не отменён");
            Assert.That(action.PhaseIndex, Is.GreaterThanOrEqualTo((byte)CombatActionPhase.Active), "удар дошёл до активной фазы");
        }

        /// <summary>Тики замаха; с <paramref name="leaveTick"/> враг стоит на <paramref name="leaveDistance"/>.</summary>
        private void RunWindup(GameEntity troll, GameEntity enemy, uint leaveTick, uint endTick, float leaveDistance = FAR)
        {
            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_contexts, _catalog);
            AdvanceMobActionsSystem advance = new AdvanceMobActionsSystem(_contexts, _catalog, _settings);

            for (uint tick = START_TICK + 1u; tick < endTick; tick++)
            {
                if (tick == leaveTick && enemy != null)
                    enemy.ReplacePosition(EnemyFeetAt(leaveDistance, 0f));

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
            enemy.AddBodyHitbox(BodyHitbox.Standing(ENEMY_RADIUS, ENEMY_HEIGHT));

            return enemy;
        }

        private static float3 EnemyFeetAt(float distance, float height)
        {
            float3 bearing = math.mul(quaternion.RotateY(math.radians(ENEMY_BEARING_DEGREES)), new float3(0f, 0f, distance));

            return _feet + bearing + new float3(0f, height, 0f);
        }

        private BodyHitbox RecordedAt(uint tick, GameEntity troll)
        {
            Assert.That(_history.TryGetPose(tick, troll.networkId.Value, out CombatHistoryPose pose), Is.True);

            return pose.Hitbox;
        }

        private static CombatHitShape Point(float3 center)
        {
            return new CombatHitShape(CombatHitShapeType.Sphere, center, 0f, POINT_RADIUS, 0f, 0f, BodyHitbox.TORSO_ZONE, FULL_DAMAGE);
        }

        private static float MultiplierOf(CombatHitShape attack, BodyHitbox hitbox, GameEntity troll)
        {
            List<CombatHitShape> zones = new List<CombatHitShape>();
            hitbox.AddZonesTo(zones, troll.position.Value, troll.rotation.Value, BodyHitbox.TORSO_ZONE, FULL_DAMAGE);
            Assert.That(CombatHitQuery.TryHit(attack, new HitboxPose(troll.networkId.Value, zones), out CombatHitResult result), Is.True);

            return result.DamageMultiplier;
        }
    }
}
