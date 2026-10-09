using System.Collections.Generic;
using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.Combat;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.AI
{
    /// <summary>Существо сохраняет близкого врага в поле зрения при отходе и остановке.</summary>
    [TestFixture]
    public sealed class MobFacingTests
    {
        private const int SEED = 741;
        private const int WOLF_COUNT = 12;
        private const int PACK_COLUMNS = 4;
        private const int FIGHT_TICKS = 600;
        private const int ACQUIRE_TICKS = 30;
        private const int INITIAL_TURN_TICKS = 10;
        private const int SETTLE_TICKS = 60;
        private const int REMEMBER_TICKS = 360;
        private const int FORGET_TICKS = 300;
        private const int FLY_STEPS = 6;
        private const float PACK_FIRST_X = -3f;
        private const float PACK_FIRST_Z = -4f;
        private const float PACK_SPACING = 2f;
        private const float CELL_CENTER = 0.5f;
        private const float PLAYER_ABOVE = 5f;
        private const float CLOSE_FLY_DISTANCE = 0.8f;
        private const float WITHIN_SIGHT_HEIGHT = 15.5f;
        private const float BEYOND_SIGHT_HEIGHT = 17f;
        private const float SIGHT_DISTANCE = 16f;
        private const float MIN_FACING_DOT = 0.5f;
        private const float WAIT_DISTANCE = 4f;
        private const float RETREAT_START_DISTANCE = 2f;
        private const float APPROACH_START_DISTANCE = 8f;
        private const float RETREAT_SPEED_SHARE = 0.4f;
        private const float APPROACH_SPEED_SHARE = 1f;
        private const float MOVEMENT_EPSILON = 0.001f;
        private const float STOP_DIRECTION_SQUARED = 0.00001f;
        private const int MIN_STOPPED_TICKS = 10;

        [Test]
        public void TwelveWolves_AfterTheirAttackFaceTheEnemyWhileRetreatingInWait()
        {
            using (MobTestScene scene = new MobTestScene(SEED))
            {
                float3 playerFeet = new float3(0f, MobTestScene.GROUND, 0f);
                GameEntity player = scene.SpawnPlayer(playerFeet);
                GameEntity pack = scene.CreatePack();
                List<GameEntity> wolves = SpawnWolves(scene, pack.packId.Value);
                HashSet<uint> attackingIds = new HashSet<uint>();
                float3[] previousFeet = new float3[WOLF_COUNT];
                int retreatTicks = 0;
                float worstFacingDot = 1f;
                string worstWitness = string.Empty;

                for (int index = 0; index < WOLF_COUNT; index++)
                    previousFeet[index] = wolves[index].position.Value;

                for (int tick = 0; tick < FIGHT_TICKS; tick++)
                {
                    // Голого игрока может слегка растолкать стая; сценарий держит его у той же точки каждый тик.
                    player.ReplacePosition(playerFeet);
                    scene.RunTicks(1);

                    for (int index = 0; index < WOLF_COUNT; index++)
                    {
                        GameEntity wolf = wolves[index];
                        uint id = wolf.networkId.Value;
                        bool isAttacking = wolf.combatActionState.Value.ActionId == (ushort)CombatActionId.CreatureAttack;

                        if (isAttacking)
                            attackingIds.Add(id);

                        float2 movement = wolf.position.Value.xz - previousFeet[index].xz;
                        previousFeet[index] = wolf.position.Value;
                        float2 towardsEnemy = UnitTowards(wolf, player);
                        bool isRetreating = tick >= INITIAL_TURN_TICKS && attackingIds.Contains(id)
                            && scene.StateNameOf(wolf) == MobBehaviourDefaults.WAIT_ATTACK && wolf.hasMobMoveGoal
                            && math.dot(wolf.direction.Value.xz, towardsEnemy) < -MOVEMENT_EPSILON
                            && math.dot(movement, towardsEnemy) < -MOVEMENT_EPSILON;

                        if (isRetreating == false)
                            continue;

                        retreatTicks++;
                        float facingDot = FacingDot(wolf, player);

                        if (facingDot < worstFacingDot)
                        {
                            worstFacingDot = facingDot;
                            worstWitness = Describe(scene, wolf, player);
                        }
                    }
                }

                Assert.That(attackingIds.Count, Is.GreaterThan(0), "Наблюдалась хотя бы одна настоящая атака");
                Assert.That(retreatTicks, Is.GreaterThan(0), "Наблюдался отход в Wait после собственной атаки");
                Assert.That(worstFacingDot, Is.GreaterThanOrEqualTo(MIN_FACING_DOT), worstWitness + "; retreat ticks " + retreatTicks);
            }
        }

        [Test]
        public void WaitingCreature_RetreatsAtFortyPercentAndApproachesAtFullSpeed()
        {
            WaitForAttackActivityData activity = new WaitForAttackActivityData();
            MobSituation situation = new MobSituation
            {
                HasTarget = true,
                TargetPosition = float3.zero,
                Position = new float3(0f, 0f, -RETREAT_START_DISTANCE),
                AttackWaitDistance = WAIT_DISTANCE
            };
            MobDecision retreat = new MobDecision();
            activity.Act(situation, ref retreat);
            situation.Position.z = -APPROACH_START_DISTANCE;
            MobDecision approach = new MobDecision();
            activity.Act(situation, ref approach);

            Assert.That(retreat.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(retreat.Goal.z, Is.LessThan(-RETREAT_START_DISTANCE), "Близкий ожидающий отступает");
            Assert.That(retreat.SpeedShare, Is.EqualTo(RETREAT_SPEED_SHARE), "Отход спиной медленнее обычного бега");
            Assert.That(approach.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(approach.Goal.z, Is.GreaterThan(-APPROACH_START_DISTANCE), "Дальний ожидающий подходит к врагу");
            Assert.That(approach.SpeedShare, Is.EqualTo(APPROACH_SPEED_SHARE), "Подход сохраняет полную скорость");
        }

        [Test]
        public void Wolf_StationaryPlayerFiveMetersAboveWithHalfMeterOffsetRemainsRemembered()
        {
            using (MobTestScene scene = new MobTestScene(SEED))
            {
                float3 wolfFeet = new float3(CELL_CENTER, MobTestScene.GROUND, CELL_CENTER);
                GameEntity wolf = scene.SpawnWolf(wolfFeet, 0f);
                float3 playerFeet = wolfFeet + new float3(0f, PLAYER_ABOVE, CELL_CENTER);
                GameEntity player = scene.SpawnPlayer(playerFeet);
                WaitForSeenTarget(scene, wolf, player);
                uint firstSeenTick = wolf.mobTarget.LastSeenTick;
                int stoppedTicks = ObserveRememberedTarget(scene, wolf, player, REMEMBER_TICKS);

                Assert.That(player.position.Value, Is.EqualTo(playerFeet));
                Assert.That(stoppedTicks, Is.GreaterThanOrEqualTo(MIN_STOPPED_TICKS), "Волк действительно остановился под игроком");
                Assert.That(wolf.mobTarget.LastSeenTick, Is.GreaterThan(firstSeenTick + FORGET_TICKS), "Память обновилась после полного срока забывания");
                Assert.That(wolf.hasMobSight, Is.True, Describe(scene, wolf, player));
            }
        }

        [Test]
        public void StoppedBat_PlayerFliesFromFrontToBackAtTheSameHeightAndRemainsRemembered()
        {
            using (MobTestScene scene = new MobTestScene(SEED))
            {
                GameEntity pack = scene.CreatePack();
                GameEntity bat = scene.SpawnPackBat(new float3(CELL_CENTER, MobTestScene.GROUND, CELL_CENTER), 0f, pack.packId.Value);
                float3 center = bat.position.Value;
                GameEntity player = scene.SpawnDurablePlayer(center + new float3(0f, 0f, CLOSE_FLY_DISTANCE));
                WaitForSeenTarget(scene, bat, player);
                scene.RunTicks(INITIAL_TURN_TICKS);
                float2 firstForward = UnitForward(bat);
                float3 beforeFlight = bat.position.Value;
                Assert.That(FacingDot(bat, player), Is.GreaterThanOrEqualTo(MIN_FACING_DOT), "Перед пролётом враг перед мордой");

                // Дуга не пересекает капсулу мыши: расталкивание не должно поворачивать или двигать наблюдателя.
                for (int step = 1; step <= FLY_STEPS; step++)
                {
                    float angle = step * math.PI / FLY_STEPS;
                    float3 offset = new float3(math.sin(angle), 0f, math.cos(angle)) * CLOSE_FLY_DISTANCE;
                    player.ReplacePosition(center + offset);
                    scene.RunTicks(1);
                }

                float2 afterFlight = math.normalizesafe(player.position.Value.xz - center.xz);
                Assert.That(math.dot(firstForward, afterFlight), Is.LessThanOrEqualTo(-MIN_FACING_DOT), "Враг пересёк переднее полупространство и остановился сзади");
                Assert.That(math.distance(bat.position.Value, beforeFlight), Is.LessThanOrEqualTo(MOVEMENT_EPSILON), "Во время пролёта мышь стояла");
                Assert.That(player.position.Value.y, Is.EqualTo(bat.position.Value.y).Within(MOVEMENT_EPSILON));
                int stoppedTicks = ObserveRememberedTarget(scene, bat, player, SETTLE_TICKS);
                stoppedTicks += ObserveRememberedTarget(scene, bat, player, REMEMBER_TICKS);

                Assert.That(stoppedTicks, Is.GreaterThanOrEqualTo(FORGET_TICKS), "Проверка включает остановившуюся мышь дольше срока забывания");
                Assert.That(bat.hasMobSight, Is.True, Describe(scene, bat, player));
                Assert.That(FacingDot(bat, player), Is.GreaterThanOrEqualTo(MIN_FACING_DOT), Describe(scene, bat, player));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EnemyDirectlyAboveWithinSixteenMeters_IsSeen(bool isBat)
        {
            using (MobTestScene scene = new MobTestScene(SEED))
            {
                GameEntity mob = SpawnObserver(scene, isBat);
                GameEntity player = scene.SpawnPlayer(mob.position.Value + new float3(0f, WITHIN_SIGHT_HEIGHT, 0f));
                Assert.That(scene.Behaviour.SightDistance, Is.EqualTo(SIGHT_DISTANCE));
                Assert.That(SightDistance(mob, player), Is.LessThan(SIGHT_DISTANCE));

                WaitForSeenTarget(scene, mob, player);

                Assert.That(mob.mobSight.NetworkId, Is.EqualTo(player.networkId.Value));
                Assert.That(mob.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UnknownEnemyBeyondSixteenMeters_IsNotDiscovered(bool isBat)
        {
            using (MobTestScene scene = new MobTestScene(SEED))
            {
                GameEntity mob = SpawnObserver(scene, isBat);
                GameEntity player = scene.SpawnPlayer(mob.position.Value + new float3(0f, BEYOND_SIGHT_HEIGHT, 0f));
                Assert.That(scene.Behaviour.SightDistance, Is.EqualTo(SIGHT_DISTANCE));
                Assert.That(SightDistance(mob, player), Is.GreaterThan(SIGHT_DISTANCE));

                for (int tick = 0; tick < REMEMBER_TICKS; tick++)
                {
                    scene.RunTicks(1);
                    Assert.That(SightDistance(mob, player), Is.GreaterThan(SIGHT_DISTANCE), "цель оставалась за пределом первого обнаружения");
                    Assert.That(mob.hasMobSight, Is.False, Describe(scene, mob, player));
                    Assert.That(mob.hasMobTarget, Is.False, "неизвестный дальний враг ещё не обнаружен: " + Describe(scene, mob, player));
                }
            }
        }

        private List<GameEntity> SpawnWolves(MobTestScene scene, uint packId)
        {
            List<GameEntity> wolves = new List<GameEntity>(WOLF_COUNT);

            for (int index = 0; index < WOLF_COUNT; index++)
            {
                float3 feet = new float3(
                    PACK_FIRST_X + (index % PACK_COLUMNS) * PACK_SPACING,
                    MobTestScene.GROUND,
                    PACK_FIRST_Z - (index / PACK_COLUMNS) * PACK_SPACING
                );
                float yaw = math.atan2(-feet.x, -feet.z);
                wolves.Add(scene.SpawnPackWolf(feet, yaw, packId));
            }

            return wolves;
        }

        private GameEntity SpawnObserver(MobTestScene scene, bool isBat)
        {
            float3 feet = new float3(CELL_CENTER, MobTestScene.GROUND, CELL_CENTER);

            return isBat ? scene.SpawnBat(feet, 0f) : scene.SpawnWolf(feet, 0f);
        }

        private void WaitForSeenTarget(MobTestScene scene, GameEntity mob, GameEntity player)
        {
            for (int tick = 0; tick < ACQUIRE_TICKS; tick++)
            {
                scene.RunTicks(1);
                bool hasSeenTarget = mob.hasMobSight && mob.mobSight.NetworkId == player.networkId.Value
                    && mob.hasMobTarget && mob.mobTarget.NetworkId == player.networkId.Value;

                if (hasSeenTarget)
                    return;
            }

            Assert.Fail("Не было начального обнаружения: " + Describe(scene, mob, player));
        }

        private int ObserveRememberedTarget(MobTestScene scene, GameEntity mob, GameEntity player, int ticks)
        {
            int stoppedTicks = 0;

            for (int tick = 0; tick < ticks; tick++)
            {
                float3 previousFeet = mob.position.Value;
                scene.RunTicks(1);
                Assert.That(mob.hasMobTarget, Is.True, "Забыл близкого неподвижного врага: " + Describe(scene, mob, player));
                Assert.That(mob.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
                bool isStopped = math.distance(previousFeet, mob.position.Value) <= MOVEMENT_EPSILON
                    && math.lengthsq(mob.direction.Value.xz) <= STOP_DIRECTION_SQUARED;

                if (isStopped)
                    stoppedTicks++;
            }

            return stoppedTicks;
        }

        private float2 UnitTowards(GameEntity mob, GameEntity player)
        {
            return math.normalizesafe(player.position.Value.xz - mob.position.Value.xz);
        }

        private float2 UnitForward(GameEntity mob)
        {
            return math.normalizesafe(math.mul(mob.rotation.Value, math.forward()).xz);
        }

        private float FacingDot(GameEntity mob, GameEntity player)
        {
            return math.dot(UnitForward(mob), UnitTowards(mob, player));
        }

        private float SightDistance(GameEntity mob, GameEntity player)
        {
            float3 eye = mob.position.Value + new float3(0f, mob.capsuleShape.Height * 0.8f, 0f);
            float3 middle = player.position.Value + new float3(0f, player.capsuleShape.Height * 0.5f, 0f);

            return math.distance(eye, middle);
        }

        private string Describe(MobTestScene scene, GameEntity mob, GameEntity player)
        {
            float dot = FacingDot(mob, player);

            return "tick " + scene.Tick + ", mob " + mob.networkId.Value + ", state " + scene.StateNameOf(mob)
                + ", feet " + mob.position.Value + ", enemy " + player.position.Value + ", facing dot " + dot;
        }
    }
}
