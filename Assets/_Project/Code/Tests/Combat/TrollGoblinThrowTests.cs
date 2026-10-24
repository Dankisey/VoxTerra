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
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Pack;

namespace _Project.Code.Tests.Combat
{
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

        private const float GRAB_BEARING_TOLERANCE = 8f;

        private const int STUNNED_WATCH_TICKS = 45;

        private readonly float3 _holdPoint = new float3(-1.8f, 2.8f, -0.15f);
        private readonly BodyThrowArc _bodyThrowArc;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly GrabActionFinder _grabActionFinder = new GrabActionFinder();
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly StrikeVolumeFinder _strikeVolumeFinder;
        private readonly MovementStep _movementStep = new MovementStep();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public TrollGoblinThrowTests()
        {
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
            _livingEntityFinder = _testComposition.Get<LivingEntityFinder>();
            _strikeVolumeFinder = _testComposition.Get<StrikeVolumeFinder>();
            _bodyThrowArc = _testComposition.Get<BodyThrowArc>();
            _characterCapabilityRules = _testComposition.Get<CharacterCapabilityRules>();
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
        }

        [Test]
        public void Throw_LiftsTheNearestPackMateOverhead_AndLandsItOnTheEnemy()
        {
            using (MobTestScene scene = new MobTestScene(SCENE_SEED, usesProjectCombat: true))
            {
                ThrowScene gang = new ThrowScene(scene, 12f);
                StartThrow(scene, gang);
                scene.RunTicks(GRAB_TICKS + LIFT_TICKS + 1);
                float3 expectedHold = gang.Troll.position.Value + math.mul(gang.Troll.rotation.Value, _holdPoint);

                Assert.That(gang.Goblin.hasHeldBody, Is.True, "Grabbed the goblin within reach");
                Assert.That(gang.Troll.holdingBody.BodyNetworkId, Is.EqualTo(gang.Goblin.networkId.Value));
                Assert.That(math.distance(gang.Goblin.position.Value, expectedHold), Is.LessThan(HOLD_TOLERANCE), "Held at the hand point above the head " + gang.Goblin.position.Value);
                Assert.That(gang.Goblin.isCanMove, Is.False, "Does not walk while held");

                RunUntilLanded(scene, gang.Goblin);

                Assert.That(gang.PlayerHealth - gang.Player.health.Current, Is.EqualTo(HIT_DAMAGE).Within(TOLERANCE), "One thrown-body hit");
                Assert.That(GOBLIN_HEALTH - gang.Goblin.health.Current, Is.EqualTo(LANDING_DAMAGE).Within(TOLERANCE), "Landing dealt damage");
                Assert.That(_characterCapabilityRules.IsStaggered(gang.Goblin.combatActionState.Value), Is.True, "And briefly staggered");
                Assert.That(gang.Goblin.hasThrownBody, Is.False);
                Assert.That(math.distance(gang.Goblin.position.Value.xz, gang.Player.position.Value.xz), Is.LessThan(2.5f), "Landed near the target");
            }
        }

        [Test]
        public void Throw_ReachesAnArcherOnALedge()
        {
            using (MobTestScene scene = new MobTestScene(SCENE_SEED, usesProjectCombat: true))
            {
                int ground = MobTestScene.GROUND;
                scene.World.PlaceBlocksInBox(new int3(-2, ground, 10), new int3(3, ground + 2, 15), BlockType.Stone);
                ThrowScene gang = new ThrowScene(scene, 12f, 3f);
                StartThrow(scene, gang);
                RunUntilLanded(scene, gang.Goblin);

                Assert.That(gang.PlayerHealth - gang.Player.health.Current, Is.EqualTo(HIT_DAMAGE).Within(TOLERANCE), "Arc reached the shooter on the ledge");
            }
        }

        [Test]
        public void Arc_ComesDownOnItsPoint_UnderTheTickedFall()
        {
            float3 from = new float3(0f, 12.6f, 0f);
            float3 course = new float3(0f, 0f, 1f);

            foreach (float3 to in new[] { new float3(0f, 10.5f, 12f), new float3(0f, 13.5f, 9f), new float3(0f, 10.5f, 17f) })
            {
                float3 velocity = _bodyThrowArc.LaunchVelocityOf(from, to, course, THROW_ANGLE, MAX_THROW_SPEED, GRAVITY);
                float3 position = from;

                while (position.z < to.z)
                {
                    velocity.y += GRAVITY * SimulationTime.TICK_DELTA;
                    float3 next = position + velocity * SimulationTime.TICK_DELTA;
                    float share = next.z >= to.z ? (to.z - position.z) / (next.z - position.z) : 1f;
                    position += (next - position) * share;
                }

                Assert.That(position.y, Is.EqualTo(to.y).Within(ARC_TOLERANCE), "Arc at " + to + " reaches its height");
            }
        }

        [Test]
        public void Finder_TakesTheNearestFreePackMate_NotABusyStaggeredOrForeignOne()
        {
            using (MobTestScene scene = new MobTestScene(SCENE_SEED, usesProjectCombat: true))
            {
                int ground = MobTestScene.GROUND;
                uint camp = scene.CreateCamp(GANG_BUDGET);
                uint otherCamp = scene.CreateCamp(GANG_BUDGET);
                GameEntity troll = scene.SpawnCampTroll(new float3(0.5f, ground, 0.5f), 0f, camp);
                GameEntity busy = scene.SpawnCampGoblin(new float3(-0.5f, ground, 1f), 0f, camp);
                GameEntity staggered = scene.SpawnCampGoblin(new float3(-0.5f, ground, 0.5f), 0f, camp);
                GameEntity foreign = scene.SpawnCampGoblin(new float3(-0.5f, ground, 0f), 0f, otherCamp);
                GameEntity free = scene.SpawnCampGoblin(new float3(-2f, ground, 2f), 0f, camp);
                busy.ReplaceCombatActionState(
                    _combatActionStateMachine.StartedAction(busy.combatActionState.Value, CombatActionId.CreatureAttack, ThrowAction(), scene.Tick));
                staggered.ReplaceCombatActionState(_combatActionStateMachine.Staggered(staggered.combatActionState.Value, scene.Tick, KICK_TICKS));
                ThrowableBodyFinder finder = new ThrowableBodyFinder(scene.World.Game,
                    bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>(),
                    livingEntityFinder: _livingEntityFinder,
                    capabilities: _characterCapabilityRules
                );
                _grabActionFinder.TryGetGrab(ThrowAction(), out GrabPackMemberCombatEffectData grab);

                Assert.That(finder.TryFind(troll, grab.HandPoint, grab.Reach, out GameEntity body), Is.True);
                Assert.That(body, Is.SameAs(free), "Busy, staggered and non-pack actors are closer");

                free.ReplacePosition(new float3(-8f, ground, 8f));

                Assert.That(finder.TryFind(troll, grab.HandPoint, grab.Reach, out _), Is.False, "Nobody within arm reach");
            }
        }

        [Test]
        public void ThrowRow_IsReady_OnlyWithAFreeGoblinUnderTheHand()
        {
            using (MobTestScene scene = new MobTestScene(SCENE_SEED, usesProjectCombat: true))
            {
                ThrowScene gang = new ThrowScene(scene, 12f);
                MobSettings settings = UnityEngine.ScriptableObject.CreateInstance<MobSettings>();
                MobSpeciesDefinition troll = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(TROLL_PATH);
                settings.AddSpeciesForAuthoring(troll);
                WorldSeed seed = new WorldSeed();
                seed.Assign(SCENE_SEED, default(TerrainParams));
                MobSituationReader reader = new MobSituationReader(scene.World.Game, settings, seed,
                    bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>(),
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    mobAttackStarterDependency: _testComposition.Get<MobAttackStarter>(),
                    packAttackPermissionRulesDependency: _testComposition.Get<PackAttackPermissionRules>(),
                    combatHitQuery: _combatHitQuery,
                    strikeVolumeFinder: _strikeVolumeFinder,
                    capabilities: _characterCapabilityRules,
                    grabActionFinderDependency: _grabActionFinder,
                    movementStep: _movementStep
                );
                scene.RunTicks(1);
                uint readyNear = reader.Read(gang.Troll, troll, scene.Tick).ReadyAttacks;
                gang.Goblin.ReplacePosition(gang.Goblin.position.Value + new float3(-10f, 0f, 0f));
                uint readyFar = reader.Read(gang.Troll, troll, scene.Tick).ReadyAttacks;
                UnityEngine.Object.DestroyImmediate(settings);

                Assert.That(troll.Attacks[THROW_ROW].Action, Is.SameAs(ThrowAction()));
                Assert.That(readyNear & (1u << THROW_ROW), Is.Not.Zero, "Goblin within reach: throw is ready");
                Assert.That(readyFar & (1u << THROW_ROW), Is.Zero, "Nobody to grab: no throw");
            }
        }

        [Test]
        public void KickInTheWindup_DropsTheGoblin_AndStunsTheTroll()
        {
            using (MobTestScene scene = new MobTestScene(SCENE_SEED, usesProjectCombat: true))
            {
                ThrowScene gang = new ThrowScene(scene, 12f);
                StartThrow(scene, gang);
                scene.RunTicks(GRAB_TICKS + LIFT_TICKS + 1);
                scene.World.Game.CreateEntity().AddStaggerRequest(gang.Troll.networkId.Value, gang.Player.networkId.Value, KICK_TICKS);
                scene.RunTicks(2);

                Assert.That(
                    _characterCapabilityRules.IsStaggered(gang.Troll.combatActionState.Value), Is.True, "Throw windup is the interrupt window");
                Assert.That(gang.Troll.combatActionState.Value.PhaseEndsAtTick - gang.Troll.combatActionState.Value.PhaseStartedAtTick, Is.EqualTo((uint)WINDOW_STAGGER_TICKS));
                Assert.That(gang.Goblin.hasHeldBody, Is.False, "Dropped the goblin");

                bool wasThrown = false;

                for (int tick = 0; tick < STUNNED_WATCH_TICKS; tick++)
                {
                    scene.RunTicks(1);
                    wasThrown |= gang.Goblin.hasThrownBody;
                }

                Assert.That(wasThrown, Is.False, "Nothing was launched");
                Assert.That(gang.Goblin.health.Current, Is.EqualTo(GOBLIN_HEALTH), "Dropped goblin took no damage");
                Assert.That(gang.Goblin.isGrounded, Is.True, "Stands on the ground");
            }
        }

        [Test]
        public void GoblinKilledInTheHand_LeavesTheTrollPuzzledOverAnEmptyHand()
        {
            using (MobTestScene scene = new MobTestScene(SCENE_SEED, usesProjectCombat: true))
            {
                ThrowScene gang = new ThrowScene(scene, 12f);
                StartThrow(scene, gang);
                scene.RunTicks(GRAB_TICKS + LIFT_TICKS + 1);
                Kill(scene, gang.Goblin, gang.Player);
                scene.RunTicks(2);

                Assert.That(gang.Troll.combatActionState.Value.DefinitionId, Is.EqualTo(EmptyHandAction().Id), "Looks at the empty hand");
                Assert.That(gang.Troll.hasHoldingBody, Is.False);
                Assert.That(EmptyHandAction().IsRootedIn(CombatActionPhase.Recovery), Is.True, "Stays still while confused");

                scene.RunTicks(FLIGHT_WAIT_TICKS);

                Assert.That(gang.Player.health.Current, Is.EqualTo(gang.PlayerHealth));
            }
        }

        [Test]
        public void ChosenGoblin_WaitsFrozenForTheHand_InsteadOfRunningOff()
        {
            using (MobTestScene scene = new MobTestScene(SCENE_SEED, usesProjectCombat: true))
            {
                ThrowScene gang = new ThrowScene(scene, 12f);
                StartThrow(scene, gang);
                scene.RunTicks(SETTLE_TICKS);
                float3 waitingAt = gang.Goblin.position.Value;

                Assert.That(gang.Goblin.hasHeldBody, Is.True, "Chosen on the first throw tick");
                Assert.That(gang.Goblin.isCanMove, Is.False, "Waits for the hand instead of running toward the enemy");
                Assert.That(gang.Goblin.isCanPerformCombatActions, Is.False, "And does not start attacks");

                scene.RunTicks(GRAB_TICKS - SETTLE_TICKS - 1);

                Assert.That(math.distance(gang.Goblin.position.Value, waitingAt), Is.LessThan(TOLERANCE), "Stands while the hand reaches");
                Assert.That(gang.Troll.holdingBody.BodyNetworkId, Is.EqualTo(gang.Goblin.networkId.Value));
            }
        }

        [Test]
        public void ChosenGoblinInFront_TrollTurnsToPutItUnderTheHand_AndBackToTheEnemyBeforeTheCourseLocks()
        {
            using (MobTestScene scene = new MobTestScene(SCENE_SEED, usesProjectCombat: true))
            {
                ThrowScene gang = new ThrowScene(scene, 12f);
                gang.Goblin.ReplacePosition(gang.Troll.position.Value + new float3(0f, 0f, 2.2f));
                Assert.That(_grabActionFinder.TryGetGrab(ThrowAction(), out GrabPackMemberCombatEffectData grab), Is.True);
                StartThrow(scene, gang);
                scene.RunTicks(GRAB_TICKS - 1);

                Assert.That(gang.Goblin.hasHeldBody, Is.True);
                Assert.That((int)(gang.Goblin.heldBody.GrabbedAtTick - scene.Tick), Is.LessThanOrEqualTo(1), "Last turn before grabbing");

                float3 toGoblin = math.mul(math.inverse(gang.Troll.rotation.Value), gang.Goblin.position.Value - gang.Troll.position.Value);
                float goblinBearing = math.degrees(math.atan2(toGoblin.x, toGoblin.z));
                float handBearing = math.degrees(math.atan2(grab.HandPoint.x, grab.HandPoint.z));

                Assert.That(goblinBearing, Is.EqualTo(handBearing).Within(GRAB_BEARING_TOLERANCE), "Goblin is within arm reach rather than directly ahead of the troll");

                scene.RunTicks(WINDUP_TICKS - ThrowAction().CourseLockTicks - GRAB_TICKS);
                float3 toPlayer = math.mul(math.inverse(gang.Troll.rotation.Value), gang.Player.position.Value - gang.Troll.position.Value);
                float playerBearing = math.degrees(math.atan2(toPlayer.x, toPlayer.z));

                Assert.That(playerBearing, Is.EqualTo(0f).Within(GRAB_BEARING_TOLERANCE), "Faces the enemy again by course lock");
            }
        }

        [Test]
        public void NobodyUnderTheHand_CallsTheThrowOff_WithoutThePuzzledLook()
        {
            using (MobTestScene scene = new MobTestScene(SCENE_SEED, usesProjectCombat: true))
            {
                ThrowScene gang = new ThrowScene(scene, 12f);
                gang.Goblin.ReplacePosition(gang.Goblin.position.Value + new float3(-10f, 0f, 0f));
                StartThrow(scene, gang);
                scene.RunTicks(SETTLE_TICKS);

                Assert.That(gang.Troll.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.None), "Windup interrupted");
                Assert.That(gang.Troll.combatActionState.Value.DefinitionId, Is.Not.EqualTo(EmptyHandAction().Id), "Confusion only follows death while held");
                Assert.That(gang.Troll.hasHoldingBody, Is.False);
            }
        }

        [Test]
        public void GoblinKilledInFlight_FallsWithoutHittingAnyone()
        {
            using (MobTestScene scene = new MobTestScene(SCENE_SEED, usesProjectCombat: true))
            {
                ThrowScene gang = new ThrowScene(scene, 12f);
                StartThrow(scene, gang);
                scene.RunTicks(WINDUP_TICKS + 4);

                Assert.That(gang.Goblin.hasThrownBody, Is.True, "Already flying");

                Kill(scene, gang.Goblin, gang.Player);
                scene.RunTicks(FLIGHT_WAIT_TICKS);

                Assert.That(gang.Player.health.Current, Is.EqualTo(gang.PlayerHealth), "Corpse hits nobody");
                Assert.That(gang.Goblin.hasThrownBody, Is.False);
            }
        }

        [Test]
        public void ThrownBodyHits_AreNeverParried()
        {
            CombatActionDefinition throwAction = ThrowAction();

            Assert.That(throwAction.IsInterruptibleIn(CombatActionPhase.Windup), Is.True, "Windup is the interrupt window");
            Assert.That(throwAction.IsInterruptibleIn(CombatActionPhase.Recovery), Is.False);
            Assert.That(throwAction.WindupTicks, Is.EqualTo(WINDUP_TICKS));
            Assert.That(throwAction.CourseLockTicks, Is.EqualTo(9), "Course locks 0.3 s before the throw");
            Assert.That(CombatSourceKind.ThrownBody, Is.Not.EqualTo(CombatSourceKind.Action), "Thrown-body hit has its own source kind and passes the parry filter");
        }

        private void StartThrow(MobTestScene scene, ThrowScene gang)
        {
            gang.Troll.ReplaceCombatActionTarget(gang.Player.networkId.Value);

            Assert.That(_testComposition.Get<MobAttackStarter>().TryStart(gang.Troll, ThrowAction(), scene.Tick, 0f), Is.True);
        }

        private void RunUntilLanded(MobTestScene scene, GameEntity goblin)
        {
            scene.RunTicks(WINDUP_TICKS + 2);

            for (int tick = 0; tick < FLIGHT_WAIT_TICKS && goblin.hasThrownBody; tick++)
                scene.RunTicks(1);
        }

        private void Kill(MobTestScene scene, GameEntity victim, GameEntity killer)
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

        private CombatActionDefinition ThrowAction()
        {
            return AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(THROW_PATH);
        }

        private CombatActionDefinition EmptyHandAction()
        {
            return AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(EMPTY_HAND_PATH);
        }

        private sealed class ThrowScene
        {
            public GameEntity Troll;
            public GameEntity Goblin;
            public GameEntity Player;
            public float PlayerHealth;

            public ThrowScene(MobTestScene scene, float distance, float playerRise = 0f)
            {
                int ground = MobTestScene.GROUND;
                uint camp = scene.CreateCamp(GANG_BUDGET);
                Troll = scene.SpawnCampTroll(new float3(0.5f, ground, 0.5f), 0f, camp);
                Goblin = scene.SpawnCampGoblin(new float3(-1f, ground, 1f), math.PI, camp);

                scene.RunTicks(SETTLE_TICKS);
                Player = scene.SpawnDurablePlayer(new float3(0.5f, ground + playerRise, 0.5f + distance));
                PlayerHealth = Player.health.Current;
            }
        }
    }
}
