using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using _Project.Code.Tests.AI;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Бросок гоблина: захват своего под рукой, вис, полёт дугой, попадание, приземление и обрывы.</summary>
    [TestFixture]
    public sealed class TrollGoblinThrowTests
    {
        private const string THROW_PATH = "Assets/_Project/Settings/Combat/Actions/TrollGoblinThrow.asset";
        private const string EMPTY_HAND_PATH = "Assets/_Project/Settings/Combat/Actions/TrollEmptyHand.asset";
        private const string TROLL_PATH = "Assets/_Project/Settings/Mobs/Species/Troll.asset";
        private const int SCENE_SEED = 31;
        private const int GANG_BUDGET = 3;
        private const int GRAB_TICKS = 15;
        private const int LIFT_TICKS = 15;
        private const int WINDUP_TICKS = 45;
        private const int FLIGHT_WAIT_TICKS = 90;
        private const int WINDOW_STAGGER_TICKS = 90;
        private const int KICK_TICKS = 12;
        private const float HIT_DAMAGE = 20f;
        private const float LANDING_DAMAGE = 10f;
        private const float GOBLIN_HEALTH = 60f;
        private const float HOLD_TOLERANCE = 0.05f;
        private const float ARC_TOLERANCE = 0.15f;
        private const float GRAVITY = -25f;
        private const float THROW_ANGLE = 45f;
        private const float MAX_THROW_SPEED = 22f;
        private const float LETHAL_DAMAGE = 1000f;
        private const float TOLERANCE = 0.0001f;
        private const int THROW_ROW = 5;
        private const int SETTLE_TICKS = 2;

        /// <summary>Поворот к цели сглажен и ограничен скоростью: точно в линию он не встаёт.</summary>
        private const float GRAB_BEARING_TOLERANCE = 8f;

        /// <summary>Пока тролль оглушён и брошенный долетел бы.</summary>
        private const int STUNNED_WATCH_TICKS = 45;

        private static readonly float3 _holdPoint = new float3(-1.8f, 2.8f, -0.15f);

        [Test]
        public void Throw_LiftsTheNearestPackMateOverhead_AndLandsItOnTheEnemy()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                ThrowScene gang = ThrowScene.Create(scene, 12f);
                StartThrow(scene, gang);
                scene.RunTicks(GRAB_TICKS + LIFT_TICKS + 1);
                float3 expectedHold = gang.Troll.position.Value + math.mul(gang.Troll.rotation.Value, _holdPoint);

                Assert.That(gang.Goblin.hasHeldBody, Is.True, "схватил гоблина под рукой");
                Assert.That(gang.Troll.holdingBody.BodyNetworkId, Is.EqualTo(gang.Goblin.networkId.Value));
                Assert.That(math.distance(gang.Goblin.position.Value, expectedHold), Is.LessThan(HOLD_TOLERANCE), "висит в точке руки над головой " + gang.Goblin.position.Value);
                Assert.That(gang.Goblin.isCanMove, Is.False, "в руке сам не ходит");

                RunUntilLanded(scene, gang.Goblin);

                Assert.That(gang.PlayerHealth - gang.Player.health.Current, Is.EqualTo(HIT_DAMAGE).Within(TOLERANCE), "один удар брошенным");
                Assert.That(GOBLIN_HEALTH - gang.Goblin.health.Current, Is.EqualTo(LANDING_DAMAGE).Within(TOLERANCE), "приземление ушибло");
                Assert.That(CombatActionStateMachine.IsStaggered(gang.Goblin.combatActionState.Value), Is.True, "и оглушило на миг");
                Assert.That(gang.Goblin.hasThrownBody, Is.False);
                Assert.That(math.distance(gang.Goblin.position.Value.xz, gang.Player.position.Value.xz), Is.LessThan(2.5f), "упал рядом с целью");
            }
        }

        [Test]
        public void Throw_ReachesAnArcherOnALedge()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                int ground = MobTestScene.GROUND;
                scene.World.PlaceBlocksInBox(new int3(-2, ground, 10), new int3(3, ground + 2, 15), BlockType.Stone);
                ThrowScene gang = ThrowScene.Create(scene, 12f, 3f);
                StartThrow(scene, gang);
                RunUntilLanded(scene, gang.Goblin);

                Assert.That(gang.PlayerHealth - gang.Player.health.Current, Is.EqualTo(HIT_DAMAGE).Within(TOLERANCE), "дуга дошла до стрелка на уступе");
            }
        }

        [Test]
        public void Arc_ComesDownOnItsPoint_UnderTheTickedFall()
        {
            float3 from = new float3(0f, 12.6f, 0f);
            float3 course = new float3(0f, 0f, 1f);

            foreach (float3 to in new[] { new float3(0f, 10.5f, 12f), new float3(0f, 13.5f, 9f), new float3(0f, 10.5f, 17f) })
            {
                float3 velocity = BodyThrowArc.LaunchVelocityOf(from, to, course, THROW_ANGLE, MAX_THROW_SPEED, GRAVITY);
                float3 position = from;

                // Шаг движения: тяжесть в скорость, затем перемещение — пока тело не пролетит точку по горизонтали.
                while (position.z < to.z)
                {
                    velocity.y += GRAVITY * SimulationTime.TICK_DELTA;
                    float3 next = position + velocity * SimulationTime.TICK_DELTA;
                    float share = next.z >= to.z ? (to.z - position.z) / (next.z - position.z) : 1f;
                    position += (next - position) * share;
                }

                Assert.That(position.y, Is.EqualTo(to.y).Within(ARC_TOLERANCE), "дуга в " + to + " приходит на её высоту");
            }
        }

        [Test]
        public void Finder_TakesTheNearestFreePackMate_NotABusyStaggeredOrForeignOne()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                int ground = MobTestScene.GROUND;
                uint camp = scene.CreateCamp(GANG_BUDGET);
                uint otherCamp = scene.CreateCamp(GANG_BUDGET);
                GameEntity troll = scene.SpawnCampTroll(new float3(0.5f, ground, 0.5f), 0f, camp);
                GameEntity busy = scene.SpawnCampGoblin(new float3(-0.5f, ground, 1f), 0f, camp);
                GameEntity staggered = scene.SpawnCampGoblin(new float3(-0.5f, ground, 0.5f), 0f, camp);
                GameEntity foreign = scene.SpawnCampGoblin(new float3(-0.5f, ground, 0f), 0f, otherCamp);
                GameEntity free = scene.SpawnCampGoblin(new float3(-2f, ground, 2f), 0f, camp);
                busy.ReplaceCombatActionState(CombatActionStateMachine.StartedAction(busy.combatActionState.Value, CombatActionId.CreatureAttack, ThrowAction(), scene.Tick));
                staggered.ReplaceCombatActionState(CombatActionStateMachine.Staggered(staggered.combatActionState.Value, scene.Tick, KICK_TICKS));
                ThrowableBodyFinder finder = new ThrowableBodyFinder(scene.World.Game);
                ThrowableBodyFinder.TryGetGrab(ThrowAction(), out GrabPackMemberCombatEffectData grab);

                Assert.That(finder.TryFind(troll, grab.HandPoint, grab.Reach, out GameEntity body), Is.True);
                Assert.That(body, Is.SameAs(free), "ближе стоят занятый, оглушённый и чужой");

                free.ReplacePosition(new float3(-8f, ground, 8f));

                Assert.That(finder.TryFind(troll, grab.HandPoint, grab.Reach, out _), Is.False, "дальше руки никого");
            }
        }

        [Test]
        public void ThrowRow_IsReady_OnlyWithAFreeGoblinUnderTheHand()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                ThrowScene gang = ThrowScene.Create(scene, 12f);
                MobSettings settings = UnityEngine.ScriptableObject.CreateInstance<MobSettings>();
                MobSpeciesDefinition troll = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(TROLL_PATH);
                settings.AddSpeciesForAuthoring(troll);
                WorldSeed seed = new WorldSeed();
                seed.Assign(SCENE_SEED, default(TerrainParams));
                MobSituationReader reader = new MobSituationReader(scene.World.Game, settings, seed);
                scene.RunTicks(1);
                uint readyNear = reader.Read(gang.Troll, troll, scene.Tick).ReadyAttacks;
                gang.Goblin.ReplacePosition(gang.Goblin.position.Value + new float3(-10f, 0f, 0f));
                uint readyFar = reader.Read(gang.Troll, troll, scene.Tick).ReadyAttacks;
                UnityEngine.Object.DestroyImmediate(settings);

                Assert.That(troll.Attacks[THROW_ROW].Action, Is.SameAs(ThrowAction()));
                Assert.That(readyNear & (1u << THROW_ROW), Is.Not.Zero, "гоблин под рукой — бросок готов");
                Assert.That(readyFar & (1u << THROW_ROW), Is.Zero, "некого схватить — броска нет");
            }
        }

        [Test]
        public void KickInTheWindup_DropsTheGoblin_AndStunsTheTroll()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                ThrowScene gang = ThrowScene.Create(scene, 12f);
                StartThrow(scene, gang);
                scene.RunTicks(GRAB_TICKS + LIFT_TICKS + 1);
                scene.World.Game.CreateEntity().AddStaggerRequest(gang.Troll.networkId.Value, gang.Player.networkId.Value, KICK_TICKS);
                scene.RunTicks(2);

                Assert.That(CombatActionStateMachine.IsStaggered(gang.Troll.combatActionState.Value), Is.True, "замах броска — окно прерывания");
                Assert.That(gang.Troll.combatActionState.Value.PhaseEndsAtTick - gang.Troll.combatActionState.Value.PhaseStartedAtTick, Is.EqualTo((uint)WINDOW_STAGGER_TICKS));
                Assert.That(gang.Goblin.hasHeldBody, Is.False, "уронил гоблина");

                bool wasThrown = false;

                for (int tick = 0; tick < STUNNED_WATCH_TICKS; tick++)
                {
                    scene.RunTicks(1);
                    wasThrown |= gang.Goblin.hasThrownBody;
                }

                Assert.That(wasThrown, Is.False, "ничего не полетело");
                Assert.That(gang.Goblin.health.Current, Is.EqualTo(GOBLIN_HEALTH), "уроненный не ушибся");
                Assert.That(gang.Goblin.isGrounded, Is.True, "стоит на земле");
            }
        }

        [Test]
        public void GoblinKilledInTheHand_LeavesTheTrollPuzzledOverAnEmptyHand()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                ThrowScene gang = ThrowScene.Create(scene, 12f);
                StartThrow(scene, gang);
                scene.RunTicks(GRAB_TICKS + LIFT_TICKS + 1);
                Kill(scene, gang.Goblin, gang.Player);
                scene.RunTicks(2);

                Assert.That(gang.Troll.combatActionState.Value.DefinitionId, Is.EqualTo(EmptyHandAction().Id), "смотрит на пустую руку");
                Assert.That(gang.Troll.hasHoldingBody, Is.False);
                Assert.That(EmptyHandAction().IsRootedIn(CombatActionPhase.Recovery), Is.True, "растерянный стоит на месте");

                scene.RunTicks(FLIGHT_WAIT_TICKS);

                Assert.That(gang.Player.health.Current, Is.EqualTo(gang.PlayerHealth));
            }
        }

        [Test]
        public void ChosenGoblin_WaitsFrozenForTheHand_InsteadOfRunningOff()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                ThrowScene gang = ThrowScene.Create(scene, 12f);
                StartThrow(scene, gang);
                scene.RunTicks(SETTLE_TICKS);
                float3 waitingAt = gang.Goblin.position.Value;

                Assert.That(gang.Goblin.hasHeldBody, Is.True, "выбран с первого тика броска");
                Assert.That(gang.Goblin.isCanMove, Is.False, "ждёт руку и не бежит к врагу");
                Assert.That(gang.Goblin.isCanPerformCombatActions, Is.False, "и не начинает атак");

                scene.RunTicks(GRAB_TICKS - SETTLE_TICKS - 1);

                Assert.That(math.distance(gang.Goblin.position.Value, waitingAt), Is.LessThan(TOLERANCE), "стоит, пока рука тянется");
                Assert.That(gang.Troll.holdingBody.BodyNetworkId, Is.EqualTo(gang.Goblin.networkId.Value));
            }
        }

        /// <remarks>Гоблин прямо перед троллем, а рука опускается слева впереди: тролль доворачивается вправо.</remarks>
        [Test]
        public void ChosenGoblinInFront_TrollTurnsToPutItUnderTheHand_AndBackToTheEnemyBeforeTheCourseLocks()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                ThrowScene gang = ThrowScene.Create(scene, 12f);
                gang.Goblin.ReplacePosition(gang.Troll.position.Value + new float3(0f, 0f, 2.2f));
                Assert.That(ThrowableBodyFinder.TryGetGrab(ThrowAction(), out GrabPackMemberCombatEffectData grab), Is.True);
                StartThrow(scene, gang);
                scene.RunTicks(GRAB_TICKS - 1);

                Assert.That(gang.Goblin.hasHeldBody, Is.True);
                Assert.That((int)(gang.Goblin.heldBody.GrabbedAtTick - scene.Tick), Is.LessThanOrEqualTo(1), "последний поворот перед захватом");

                float3 toGoblin = math.mul(math.inverse(gang.Troll.rotation.Value), gang.Goblin.position.Value - gang.Troll.position.Value);
                float goblinBearing = math.degrees(math.atan2(toGoblin.x, toGoblin.z));
                float handBearing = math.degrees(math.atan2(grab.HandPoint.x, grab.HandPoint.z));

                Assert.That(goblinBearing, Is.EqualTo(handBearing).Within(GRAB_BEARING_TOLERANCE), "гоблин под рукой, а не прямо перед троллем");

                scene.RunTicks(WINDUP_TICKS - ThrowAction().CourseLockTicks - GRAB_TICKS);
                float3 toPlayer = math.mul(math.inverse(gang.Troll.rotation.Value), gang.Player.position.Value - gang.Troll.position.Value);
                float playerBearing = math.degrees(math.atan2(toPlayer.x, toPlayer.z));

                Assert.That(playerBearing, Is.EqualTo(0f).Within(GRAB_BEARING_TOLERANCE), "к фиксации курса снова лицом к врагу");
            }
        }

        [Test]
        public void NobodyUnderTheHand_CallsTheThrowOff_WithoutThePuzzledLook()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                ThrowScene gang = ThrowScene.Create(scene, 12f);
                gang.Goblin.ReplacePosition(gang.Goblin.position.Value + new float3(-10f, 0f, 0f));
                StartThrow(scene, gang);
                scene.RunTicks(SETTLE_TICKS);

                Assert.That(gang.Troll.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.None), "замах оборван");
                Assert.That(gang.Troll.combatActionState.Value.DefinitionId, Is.Not.EqualTo(EmptyHandAction().Id), "растерянность — только по убитому в руке");
                Assert.That(gang.Troll.hasHoldingBody, Is.False);
            }
        }

        [Test]
        public void GoblinKilledInFlight_FallsWithoutHittingAnyone()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                ThrowScene gang = ThrowScene.Create(scene, 12f);
                StartThrow(scene, gang);
                scene.RunTicks(WINDUP_TICKS + 4);

                Assert.That(gang.Goblin.hasThrownBody, Is.True, "уже летит");

                Kill(scene, gang.Goblin, gang.Player);
                scene.RunTicks(FLIGHT_WAIT_TICKS);

                Assert.That(gang.Player.health.Current, Is.EqualTo(gang.PlayerHealth), "труп никого не бьёт");
                Assert.That(gang.Goblin.hasThrownBody, Is.False);
            }
        }

        [Test]
        public void ThrownBodyHits_AreNeverParried()
        {
            CombatActionDefinition throwAction = ThrowAction();

            Assert.That(throwAction.IsInterruptibleIn(CombatActionPhase.Windup), Is.True, "замах — окно прерывания");
            Assert.That(throwAction.IsInterruptibleIn(CombatActionPhase.Recovery), Is.False);
            Assert.That(throwAction.WindupTicks, Is.EqualTo(WINDUP_TICKS));
            Assert.That(throwAction.CourseLockTicks, Is.EqualTo(9), "курс фиксируется за 0.3 с до броска");
            Assert.That(CombatSourceKind.ThrownBody, Is.Not.EqualTo(CombatSourceKind.Action), "попадание брошенным — свой вид источника, его фильтр парирования пропускает");
        }

        private static void StartThrow(MobTestScene scene, ThrowScene gang)
        {
            gang.Troll.ReplaceCombatActionTarget(gang.Player.networkId.Value);

            Assert.That(MobAttackStarter.TryStart(gang.Troll, ThrowAction(), scene.Tick, 0f), Is.True);
        }

        private static void RunUntilLanded(MobTestScene scene, GameEntity goblin)
        {
            scene.RunTicks(WINDUP_TICKS + 2);

            for (int tick = 0; tick < FLIGHT_WAIT_TICKS && goblin.hasThrownBody; tick++)
                scene.RunTicks(1);
        }

        private static void Kill(MobTestScene scene, GameEntity victim, GameEntity killer)
        {
            scene.World.Game.CreateEntity().AddDamageRequest(
                victim.networkId.Value,
                killer.networkId.Value,
                LETHAL_DAMAGE,
                CombatSourceKind.Environment,
                0,
                0,
                0,
                scene.Tick,
                0u,
                true
            );
        }

        private static CombatActionDefinition ThrowAction()
        {
            return AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(THROW_PATH);
        }

        private static CombatActionDefinition EmptyHandAction()
        {
            return AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(EMPTY_HAND_PATH);
        }

        /// <summary>Тролль лицом к игроку, гоблин его шайки под левой рукой спиной к игроку: сам не увидит и не начнёт стрелять.</summary>
        private sealed class ThrowScene
        {
            public GameEntity Troll;
            public GameEntity Goblin;
            public GameEntity Player;
            public float PlayerHealth;

            public static ThrowScene Create(MobTestScene scene, float distance, float playerRise = 0f)
            {
                int ground = MobTestScene.GROUND;
                uint camp = scene.CreateCamp(GANG_BUDGET);
                ThrowScene gang = new ThrowScene
                {
                    Troll = scene.SpawnCampTroll(new float3(0.5f, ground, 0.5f), 0f, camp),
                    Goblin = scene.SpawnCampGoblin(new float3(-1f, ground, 1f), math.PI, camp)
                };

                // Разрешения новый моб получает со своим первым тиком; врага ещё нет, и сам тролль атаку не начнёт.
                scene.RunTicks(SETTLE_TICKS);
                gang.Player = scene.SpawnDurablePlayer(new float3(0.5f, ground + playerRise, 0.5f + distance));
                gang.PlayerHealth = gang.Player.health.Current;

                return gang;
            }
        }
    }
}
