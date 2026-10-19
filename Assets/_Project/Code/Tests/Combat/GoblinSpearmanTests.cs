using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.AI.Conditions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
using _Project.Code.Shared.World;
using _Project.Code.Tests.AI;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Копейщик: тычок вблизи, рывок с разбега издали — прямо по курсу, обрыв попаданием, юз после промаха, шлепок о стену.</summary>
    [TestFixture]
    public sealed class GoblinSpearmanTests
    {
        private const string SPEARMAN_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinSpearman.asset";
        private const string CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string ACTIONS_PATH = "Assets/_Project/Settings/Combat/Actions/";
        private const string ATTACK_STATE = "Attack";
        private const int SCENE_SEED = 23;
        private const int START_WAIT_TICKS = 60;
        private const float TOLERANCE = 0.0001f;
        private const float CHARGE_DAMAGE = 15f;
        private const float SIDESTEP_X = 5f;
        private const float COURSE_DRIFT = 0.3f;
        private const int WALL_STAGGER_TICKS = 30;
        private const float BOUNCE_BACK = 0.2f;
        private const int SETTLE_TICKS = 5;

        [Test]
        public void Rows_ThrustUpClose_ChargeFromAfar_WithItsCooldown()
        {
            MobSpeciesDefinition spearman = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPEARMAN_PATH);
            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(CATALOG_PATH);

            Assert.That(spearman.Attacks.Count, Is.EqualTo(2));
            AssertRow(spearman.Attacks[0], "GoblinSpearThrust", 0f, 2.5f, 3, 60);
            AssertRow(spearman.Attacks[1], "GoblinSpearCharge", 3f, 8f, 2, 0);
            Assert.That(spearman.Attacks[1].TicksAfterAnyAttack, Is.EqualTo(180), "рывок открывает бой: 6 с после любой атаки");
            Assert.That(spearman.Attacks[0].TicksAfterAnyAttack, Is.Zero);
            Assert.That(catalog.Definitions.ActionById(Action("GoblinSpearBounce").Id), Is.SameAs(Action("GoblinSpearBounce")), "отскок в боевом каталоге");
            Assert.That(spearman.PackTurnCost, Is.EqualTo(1));
            Assert.That(spearman.MaxHealth, Is.EqualTo(60f));
            Assert.That(spearman.MoveSpeed, Is.EqualTo(5f));
        }

        [Test]
        public void Charge_RunsAlongItsCourseThreeTimesTheRunningSpeed_AndSkidsToAStop()
        {
            CombatActionDefinition charge = Action("GoblinSpearCharge");

            Assert.That(charge.WindupTicks, Is.EqualTo(24), "0.8 с разгона");
            Assert.That(charge.CourseLockTicks, Is.EqualTo(6), "курс замирает за 0.2 с до рывка");
            Assert.That(charge.ActiveTicks, Is.EqualTo(16), "8 м на 15 м/с");
            Assert.That(charge.RecoveryTicks, Is.EqualTo(24), "0.8 с юза");
            Assert.That(charge.ChasesAlongCourse, Is.True);
            Assert.That(charge.ChaseSpeedShare, Is.EqualTo(3f).Within(TOLERANCE));
            Assert.That(charge.ChasesIn(CombatActionPhase.Active), Is.True);
            Assert.That(charge.SlowsChaseIn(CombatActionPhase.Recovery), Is.True);
            Assert.That(charge.WallStaggerTicks, Is.EqualTo(WALL_STAGGER_TICKS));
            Assert.That(charge.HitFollowUp, Is.SameAs(Action("GoblinSpearBounce")));
            Assert.That(charge.IsUnparryable, Is.False);
        }

        [Test]
        public void Behaviour_StartsAttacking_FromTheFarEndOfTheCharge()
        {
            MobSpeciesDefinition spearman = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPEARMAN_PATH);
            bool entersFromChargeRange = false;

            foreach (MobStateData state in spearman.Behaviour.States)
            {
                foreach (MobTransitionData transition in state.Transitions)
                {
                    bool entersAttack = transition.TargetStateKey == ATTACK_STATE && transition.Condition is TargetWithinConditionData within
                        && within.IsInverted == false;

                    if (entersAttack)
                        entersFromChargeRange |= ((TargetWithinConditionData)transition.Condition).Distance >= 8f;
                }
            }

            Assert.That(entersFromChargeRange, Is.True);
            Assert.That(spearman.AttackApproachDistance, Is.GreaterThan(8f), "место в очереди берёт и с дальнего края рывка");
        }

        [Test]
        public void ChargeIntoTheEnemy_StopsDeadOnTheHit_AndBouncesBack()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                float ground = MobTestScene.GROUND;
                GameEntity goblin = scene.SpawnSpearman(new float3(0.5f, ground, 0.5f), 0f);
                GameEntity player = scene.SpawnDurablePlayer(new float3(0.5f, ground, 6.5f));
                float health = player.health.Current;
                RunUntilDefinition(scene, goblin, Action("GoblinSpearCharge").Id);
                bool hasBounced = false;
                float closest = float.MaxValue;
                float bounceStartZ = float.NaN;

                for (int tick = 0; tick < START_WAIT_TICKS; tick++)
                {
                    scene.RunTicks(1);
                    bool isBouncing = goblin.combatActionState.Value.DefinitionId == Action("GoblinSpearBounce").Id;

                    if (isBouncing && hasBounced == false)
                        bounceStartZ = goblin.position.Value.z;

                    hasBounced |= isBouncing;
                    closest = math.min(closest, player.position.Value.z - goblin.position.Value.z);
                }

                Assert.That(health - player.health.Current, Is.EqualTo(CHARGE_DAMAGE).Within(TOLERANCE), "один удар рывка");
                Assert.That(hasBounced, Is.True, "попадание переводит в отскок");
                Assert.That(closest, Is.GreaterThan(0f), "встал перед врагом, а не пробежал сквозь");
                Assert.That(goblin.position.Value.z, Is.LessThan(bounceStartZ - BOUNCE_BACK), "отдача отбрасывает назад от врага");
            }
        }

        [Test]
        public void ChargeWhenTheEnemySidesteps_KeepsItsCourse_MissesAndSkids()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                float ground = MobTestScene.GROUND;
                float3 start = new float3(0.5f, ground, 0.5f);
                GameEntity goblin = scene.SpawnSpearman(start, 0f);
                GameEntity player = scene.SpawnDurablePlayer(new float3(0.5f, ground, 6.5f));
                float health = player.health.Current;
                CombatActionDefinition charge = Action("GoblinSpearCharge");
                RunUntilDefinition(scene, goblin, charge.Id);
                RunWhileInWindup(scene, goblin);
                player.ReplacePosition(new float3(SIDESTEP_X, ground, 6.5f));
                float3 dashStart = goblin.position.Value;
                scene.RunTicks(charge.ActiveTicks);
                float3 dashEnd = goblin.position.Value;
                scene.RunTicks(charge.RecoveryTicks / 2);
                float3 skidMiddle = goblin.position.Value;
                scene.RunTicks(charge.RecoveryTicks / 2);
                float3 skidEnd = goblin.position.Value;

                Assert.That(player.health.Current, Is.EqualTo(health), "шаг вбок спас");
                Assert.That(math.abs(dashEnd.x - dashStart.x), Is.LessThan(COURSE_DRIFT), "рывок не доворачивает за врагом");
                Assert.That(dashEnd.z - dashStart.z, Is.GreaterThan(6f), "бежит втрое быстрее бега: " + (dashEnd.z - dashStart.z));
                Assert.That(skidMiddle.z - dashEnd.z, Is.GreaterThan(skidEnd.z - skidMiddle.z), "юз гаснет к концу отхода");
                Assert.That(skidEnd.z - skidMiddle.z, Is.GreaterThan(0f), "тело протаскивает до конца");
            }
        }

        [Test]
        public void Thrust_HoldsBackTheCharge_ForItsWaitAfterAnyAttack()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                float ground = MobTestScene.GROUND;
                GameEntity goblin = scene.SpawnSpearman(new float3(0.5f, ground, 0.5f), 0f);
                scene.SpawnDurablePlayer(new float3(0.5f, ground, 2.2f));
                RunUntilDefinition(scene, goblin, Action("GoblinSpearThrust").Id);
                uint thrustStart = goblin.combatActionState.Value.ActionStartedAtTick;
                MobAttackOption charge = Spearman().Attacks[1];
                MobAttackCooldownBuffer cooldowns = goblin.mobAttackCooldowns.Value;

                Assert.That(cooldowns.ReadyAtTickOf(0), Is.EqualTo(thrustStart + (uint)Spearman().Attacks[0].CooldownTicks), "тычок на своём откате");
                Assert.That(cooldowns.ReadyAtTickOf(1), Is.EqualTo(thrustStart + (uint)charge.TicksAfterAnyAttack), "рывок ждёт после тычка");
            }
        }

        [Test]
        public void Alert_IsOnlyWhileTheCreatureHasAnEnemy()
        {
            using (MobTestScene scene = MobTestScene.WithProjectCombat(SCENE_SEED))
            {
                float ground = MobTestScene.GROUND;
                GameEntity goblin = scene.SpawnSpearman(new float3(0.5f, ground, 0.5f), 0f);
                scene.RunTicks(SETTLE_TICKS);

                Assert.That(goblin.isMobAlert, Is.False, "без врага копьё тростью");

                scene.SpawnDurablePlayer(new float3(0.5f, ground, 6.5f));
                scene.RunTicks(START_WAIT_TICKS);

                Assert.That(goblin.hasMobTarget, Is.True);
                Assert.That(goblin.isMobAlert, Is.True, "заметил — наготове");
            }
        }

        [Test]
        public void RunningIntoAWall_StaggersItself_ButAStepDoesNot()
        {
            using (MovementTestWorld world = new MovementTestWorld())
            {
                GameEntity goblin = ChargingGoblin(world, out StaggerMobsRunningIntoWallsSystem walls);
                float3 feet = goblin.position.Value;
                int3 ahead = new int3((int)math.floor(feet.x), (int)feet.y, (int)math.floor(feet.z + 0.5f));
                world.PlaceBlock(ahead, BlockType.Stone);

                walls.Execute();

                Assert.That(world.Game.GetGroup(GameMatcher.StaggerRequest).count, Is.Zero, "уступ в блок — ступень, его рывок перескакивает");

                world.PlaceBlock(ahead + new int3(0, 1, 0), BlockType.Stone);

                walls.Execute();

                GameEntity[] requests = world.Game.GetGroup(GameMatcher.StaggerRequest).GetEntities();
                Assert.That(requests.Length, Is.EqualTo(1));
                Assert.That(requests[0].staggerRequest.TargetNetworkId, Is.EqualTo(goblin.networkId.Value));
                Assert.That(requests[0].staggerRequest.SourceNetworkId, Is.EqualTo(goblin.networkId.Value), "оглушает сам себя");
                Assert.That(requests[0].staggerRequest.DurationTicks, Is.EqualTo(WALL_STAGGER_TICKS));
            }
        }

        [Test]
        public void AttackActivity_InTheCharge_RunsStraightAlongTheCourse_WithoutLookingAtTheEnemy()
        {
            MobSituation situation = new MobSituation
            {
                HasTarget = true,
                SeesTarget = true,
                Position = float3.zero,
                TargetPosition = new float3(4f, 0f, 6f),
                ChaseSpeedShare = 3f,
                ChaseCourse = new float3(0f, 0f, 1f),
                IsActing = true
            };
            MobDecision decision = default(MobDecision);

            AttackActivityData.Create(1f).Act(situation, ref decision);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.RunStraight));
            Assert.That(decision.SpeedShare, Is.EqualTo(3f).Within(TOLERANCE));
            Assert.That(decision.Goal.x, Is.EqualTo(0f).Within(TOLERANCE), "по курсу, а не к врагу");
            Assert.That(decision.Goal.z, Is.GreaterThan(0f));
            Assert.That(decision.HasLookGoal, Is.False, "тело смотрит туда, куда бежит");
        }

        private static GameEntity ChargingGoblin(MovementTestWorld world, out StaggerMobsRunningIntoWallsSystem walls)
        {
            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(CATALOG_PATH);
            MobSpeciesDefinition spearman = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPEARMAN_PATH);
            MobSettings settings = ScriptableObject.CreateInstance<MobSettings>();
            settings.AddSpeciesForAuthoring(spearman);
            MobEntityFactory factory = new MobEntityFactory(world.Contexts, new NetworkIdAllocator(world.Contexts), catalog, settings);
            GameEntity goblin = factory.Create(spearman, MobSpawn.At(MovementTestWorld.GroundPosition(0.5f, 0.5f), 0f));
            const uint tick = 100u;
            world.Game.SetSimulationTick((int)tick);
            CombatActionDefinition charge = Action("GoblinSpearCharge");
            CombatActionState started = CombatActionStateMachine.StartedAction(goblin.combatActionState.Value, CombatActionId.CreatureAttack, charge, tick);
            goblin.ReplaceCombatActionState(CombatActionStateMachine.WithPhase(started, CombatActionPhase.Active, tick, charge.ActiveTicks).WithLockedYaw(0f));
            new ResolveCharacterCapabilitiesSystem(world.Contexts, catalog).Execute();
            walls = new StaggerMobsRunningIntoWallsSystem(world.Contexts, catalog, world);
            Object.DestroyImmediate(settings);

            return goblin;
        }

        private static void RunUntilDefinition(MobTestScene scene, GameEntity mob, ushort definitionId)
        {
            for (int tick = 0; tick < START_WAIT_TICKS; tick++)
            {
                if (mob.combatActionState.Value.DefinitionId == definitionId)
                    return;

                scene.RunTicks(1);
            }

            Assert.Fail("копейщик не начал действие " + definitionId + "; состояние " + scene.StateNameOf(mob));
        }

        private static void RunWhileInWindup(MobTestScene scene, GameEntity mob)
        {
            for (int tick = 0; tick < START_WAIT_TICKS; tick++)
            {
                CombatActionState action = mob.combatActionState.Value;
                bool hasDashStarted = (CombatActionPhase)action.PhaseIndex == CombatActionPhase.Active && scene.Tick >= action.PhaseStartedAtTick;

                if (hasDashStarted)
                    return;

                scene.RunTicks(1);
            }

            Assert.Fail("рывок не начался");
        }

        private static void AssertRow(MobAttackOption row, string action, float minDistance, float maxDistance, int weight, int cooldownTicks)
        {
            Assert.That(row.Action.name, Is.EqualTo(action));
            Assert.That(row.MinDistance, Is.EqualTo(minDistance).Within(TOLERANCE), action);
            Assert.That(row.MaxDistance, Is.EqualTo(maxDistance).Within(TOLERANCE), action);
            Assert.That(row.Weight, Is.EqualTo(weight), action);
            Assert.That(row.CooldownTicks, Is.EqualTo(cooldownTicks), action);
        }

        private static MobSpeciesDefinition Spearman()
        {
            return AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPEARMAN_PATH);
        }

        private static CombatActionDefinition Action(string name)
        {
            CombatActionDefinition action = AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(ACTIONS_PATH + name + ".asset");
            Assert.That(action, Is.Not.Null, name);

            return action;
        }
    }
}
