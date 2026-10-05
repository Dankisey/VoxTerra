using System.Collections.Generic;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.AI
{
    /// <summary>Поведение воспроизводимо: тот же сид — те же решения и шаги, а решения стаи разнесены по тикам.</summary>
    /// <remarks>
    /// Прогон — стычка на плоском полу со стеной: шесть волколаков у дома, игрок идёт мимо, его замечают,
    /// гонятся и кусают. Серверный ИИ — не replay владельца: воспроизводимость нужна, чтобы жалобу
    /// «моб застрял вот тут» можно было прогнать заново по сиду и тику.
    /// </remarks>
    [TestFixture]
    public sealed class MobBehaviourDeterminismTests
    {
        private const int SEED = 20261005;
        private const int OTHER_SEED = 7;
        private const int RUN_TICKS = 100;
        private const int WOLVES = 6;
        private const float PLAYER_SPEED = 3f;

        /// <summary>Дольше самой длинной паузы покоя волколака (150 тиков): брожение успевает начаться у всех.</summary>
        private const int CALM_TICKS = 200;

        [Test]
        public void TwoRunsWithTheSameSeed_MatchBitForBit()
        {
            List<string> first = RunSkirmish(SEED);
            List<string> second = RunSkirmish(SEED);

            Assert.That(second.Count, Is.EqualTo(first.Count));

            for (int tick = 0; tick < first.Count; tick++)
                Assert.That(second[tick], Is.EqualTo(first[tick]), "прогоны разошлись на тике " + tick);
        }

        [Test]
        public void AnotherSeed_SendsWanderersElsewhere()
        {
            string first = RunCalm(SEED);
            string other = RunCalm(OTHER_SEED);

            Assert.That(other, Is.Not.EqualTo(first), "сид не влияет на брожение");
        }

        [Test]
        public void IdleCreatures_DoNotAllDecideInTheSameTick()
        {
            using (MobTestScene scene = new MobTestScene(SEED))
            {
                List<GameEntity> wolves = scene.SpawnWolves(10);
                scene.RunTicks(1);
                int busiestTick = 0;

                for (int index = 0; index < 30; index++)
                {
                    uint[] before = NextDecisionTicksOf(wolves);
                    scene.RunTicks(1);
                    uint[] after = NextDecisionTicksOf(wolves);
                    int deciding = 0;

                    for (int wolf = 0; wolf < wolves.Count; wolf++)
                    {
                        if (after[wolf] != before[wolf])
                            deciding++;
                    }

                    busiestTick = math.max(busiestTick, deciding);
                }

                Assert.That(busiestTick, Is.LessThanOrEqualTo(2), "решения собрались в один тик");
            }
        }

        private static uint[] NextDecisionTicksOf(List<GameEntity> wolves)
        {
            uint[] ticks = new uint[wolves.Count];

            for (int index = 0; index < wolves.Count; index++)
                ticks[index] = wolves[index].mobBehaviourState.NextDecisionTick;

            return ticks;
        }

        /// <summary>Снимок каждого тика стычки строкой: точные биты позиций, направления, состояния и действия.</summary>
        private static List<string> RunSkirmish(int seed)
        {
            List<string> snapshots = new List<string>(RUN_TICKS);

            using (MobTestScene scene = CreateSceneWithWall(seed))
            {
                List<GameEntity> wolves = scene.SpawnWolves(WOLVES);
                GameEntity player = scene.SpawnPlayer(new float3(-10.5f, MobTestScene.GROUND, -9.5f));
                bool hasChased = false;

                for (int tick = 0; tick < RUN_TICKS; tick++)
                {
                    float3 step = new float3(PLAYER_SPEED * SimulationTime.TICK_DELTA, 0f, 0f);
                    player.ReplacePosition(player.position.Value + step);
                    scene.RunTicks(1);
                    snapshots.Add(Snapshot(wolves));

                    foreach (GameEntity wolf in wolves)
                        hasChased |= wolf.hasMobTarget;
                }

                Assert.That(hasChased, Is.True, "прогон без погони ничего не проверяет");
            }

            return snapshots;
        }

        /// <summary>Волколаки без врагов: стоят и бродят по броскам сида. Снимок последнего тика.</summary>
        private static string RunCalm(int seed)
        {
            using (MobTestScene scene = CreateSceneWithWall(seed))
            {
                List<GameEntity> wolves = scene.SpawnWolves(WOLVES);
                scene.RunTicks(CALM_TICKS);

                return Snapshot(wolves);
            }
        }

        private static MobTestScene CreateSceneWithWall(int seed)
        {
            MobTestScene scene = new MobTestScene(seed);
            int ground = MobTestScene.GROUND;
            scene.World.PlaceWall(new int3(-3, ground, 2), new int3(3, ground + 2, 2), BlockType.Stone);

            return scene;
        }

        private static string Snapshot(List<GameEntity> wolves)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder();

            foreach (GameEntity wolf in wolves)
            {
                text.Append(math.asuint(wolf.position.Value).ToString())
                    .Append(math.asuint(wolf.direction.Value).ToString())
                    .Append(wolf.mobBehaviourState.StateIndex).Append('/')
                    .Append(wolf.mobBehaviourState.NextDecisionTick).Append('/')
                    .Append(wolf.combatActionState.Value.ActionId).Append(';');
            }

            return text.ToString();
        }
    }
}
