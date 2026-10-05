using System.Collections.Generic;
using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.AI
{
    /// <summary>Игрок там, куда волку не добраться: волк ходит вокруг и ищет путь, за прыжком игрока идёт следом, через 20 с сдаётся.</summary>
    /// <remarks>
    /// Отзыв КП3 2026-10-05: волк стоял на месте, пока игрок был на недостижимом уступе, и оставался у старого,
    /// когда игрок перепрыгивал на другой. Столбы — 3 блока: выше прыжка волколака.
    /// </remarks>
    [TestFixture]
    public sealed class MobWaySearchTests
    {
        private const int SEED = 5;
        private const int PILLAR_BLOCKS = 3;
        private const int REACT_TICKS = 150;
        private const int SEARCH_TICKS = 300;
        private const int GIVE_UP_WAIT_TICKS = 700;
        private const float NEAR_ENEMY = 8f;

        private static readonly int2 FirstPillar = new int2(4, 6);
        private static readonly int2 SecondPillar = new int2(-8, 10);

        private MobTestScene _scene;

        [SetUp]
        public void SetUp()
        {
            _scene = new MobTestScene(SEED);
            PlacePillar(FirstPillar);
            PlacePillar(SecondPillar);
        }

        [TearDown]
        public void TearDown()
        {
            _scene.Dispose();
        }

        [Test]
        public void EnemyOnAPillar_IsSearchedAroundFromDifferentSpots()
        {
            GameEntity wolf = SpawnWolf();
            _scene.SpawnPlayer(TopOf(FirstPillar));

            Assert.That(RunUntilState(wolf, MobBehaviourDefaults.FIND_WAY, REACT_TICKS), Is.True, "волк не взялся искать путь");

            HashSet<int2> visitedCells = new HashSet<int2>();

            for (int index = 0; index < SEARCH_TICKS; index++)
            {
                _scene.RunTicks(1);
                visitedCells.Add((int2)math.floor(wolf.position.Value.xz));
            }

            Assert.That(visitedCells.Count, Is.GreaterThan(4), "стоит на месте вместо поиска");
            Assert.That(math.distance(wolf.position.Value.xz, TopOf(FirstPillar).xz), Is.LessThan(NEAR_ENEMY), "ищет далеко от игрока");
        }

        [Test]
        public void EnemyJumpsToAnotherPillar_IsSearchedThereNotAtTheOldOne()
        {
            GameEntity wolf = SpawnWolf();
            GameEntity player = _scene.SpawnPlayer(TopOf(FirstPillar));
            Assert.That(RunUntilState(wolf, MobBehaviourDefaults.FIND_WAY, REACT_TICKS), Is.True);

            player.ReplacePosition(TopOf(SecondPillar));
            _scene.RunTicks(SEARCH_TICKS);

            float toNew = math.distance(wolf.position.Value.xz, TopOf(SecondPillar).xz);
            float toOld = math.distance(wolf.position.Value.xz, TopOf(FirstPillar).xz);

            Assert.That(toNew, Is.LessThan(toOld), "остался у старого столба");
            Assert.That(toNew, Is.LessThan(NEAR_ENEMY));
        }

        [Test]
        public void SearchingTwentySeconds_GivesUpAndDoesNotPickTheSameEnemyAgainAtOnce()
        {
            GameEntity wolf = SpawnWolf();
            GameEntity player = _scene.SpawnPlayer(TopOf(FirstPillar));
            Assert.That(RunUntilState(wolf, MobBehaviourDefaults.FIND_WAY, REACT_TICKS), Is.True);

            Assert.That(RunUntilState(wolf, MobBehaviourDefaults.GIVE_UP, GIVE_UP_WAIT_TICKS), Is.True, "не сдался за 20 с");
            _scene.RunTicks(60);

            Assert.That(wolf.hasMobTarget, Is.False, "сдавшийся снова охотится на того же игрока");
            Assert.That(wolf.hasMobIgnoredTarget, Is.True);
            Assert.That(wolf.mobIgnoredTarget.NetworkId, Is.EqualTo(player.networkId.Value));
        }

        private GameEntity SpawnWolf()
        {
            return _scene.SpawnWolf(new float3(0.5f, MobTestScene.GROUND, -3.5f), 0f);
        }

        private bool RunUntilState(GameEntity wolf, string stateName, int maxTicks)
        {
            for (int index = 0; index < maxTicks; index++)
            {
                _scene.RunTicks(1);

                if (_scene.StateNameOf(wolf) == stateName)
                    return true;
            }

            return false;
        }

        /// <summary>Столб в блок шириной и <see cref="PILLAR_BLOCKS"/> высотой.</summary>
        private void PlacePillar(int2 cell)
        {
            int ground = MobTestScene.GROUND;
            int3 bottom = new int3(cell.x, ground, cell.y);
            int3 top = new int3(cell.x, ground + PILLAR_BLOCKS - 1, cell.y);

            _scene.World.PlaceWall(bottom, top, BlockType.Stone);
        }

        private static float3 TopOf(int2 cell)
        {
            return new float3(cell.x + 0.5f, MobTestScene.GROUND + PILLAR_BLOCKS, cell.y + 0.5f);
        }
    }
}
