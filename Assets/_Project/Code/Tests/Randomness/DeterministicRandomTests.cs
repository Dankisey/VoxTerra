using _Project.Code.Shared.Randomness;
using NUnit.Framework;

namespace _Project.Code.Tests.Randomness
{
    [TestFixture]
    public sealed class DeterministicRandomTests
    {
        private const int WORLD_SEED = 12345;
        private const int OTHER_WORLD_SEED = 54321;
        private const uint MOB_NETWORK_ID = 5u;
        private const uint TICK = 100u;
        private const int SAMPLE_TICKS = 1000;
        private const int RANGE_SIZE = 100;

        private const int MAX_MATCHES_OF_INDEPENDENT_ROLLS = 30;

        [Test]
        public void SameKey_GivesSameRoll()
        {
            RandomKey key = PatrolKey(WORLD_SEED).WithTick(TICK);

            Assert.That(default(DeterministicRandom).Bits(key), Is.EqualTo(default(DeterministicRandom).Bits(key)));
            Assert.That(default(DeterministicRandom).Fraction(key), Is.EqualTo(default(DeterministicRandom).Fraction(key)));
        }

        [Test]
        public void Algorithm_MatchesGoldenValues()
        {
            RandomKey patrol = PatrolKey(WORLD_SEED).WithTick(TICK);
            RandomKey attack = new RandomKey(RandomStream.AttackChoice, WORLD_SEED).WithSubject(MOB_NETWORK_ID).WithTick(TICK);
            RandomKey spawn = new RandomKey(RandomStream.Spawn, -7);

            Assert.That(default(DeterministicRandom).Bits(patrol), Is.EqualTo(2405047449u));
            Assert.That(default(DeterministicRandom).Bits(attack), Is.EqualTo(808240201u));
            Assert.That(default(DeterministicRandom).Bits(spawn), Is.EqualTo(3662008087u));
            Assert.That(default(DeterministicRandom).Range(patrol, 0, RANGE_SIZE), Is.EqualTo(55));
        }

        [Test]
        public void DifferentStreams_GiveUnrelatedSequences()
        {
            RandomKey patrol = PatrolKey(WORLD_SEED);
            RandomKey attack = new RandomKey(RandomStream.AttackChoice, WORLD_SEED).WithSubject(MOB_NETWORK_ID);

            Assert.That(CountTicksWithSameRoll(patrol, attack), Is.LessThan(MAX_MATCHES_OF_INDEPENDENT_ROLLS));
        }

        [Test]
        public void SameMobInAnotherWorld_RollsDifferently()
        {
            Assert.That(CountTicksWithSameRoll(PatrolKey(WORLD_SEED), PatrolKey(OTHER_WORLD_SEED)), Is.LessThan(MAX_MATCHES_OF_INDEPENDENT_ROLLS));
        }

        [Test]
        public void SecondRollOfOneDecision_IsIndependentOfTheFirst()
        {
            RandomKey first = PatrolKey(WORLD_SEED);
            RandomKey second = PatrolKey(WORLD_SEED).WithRoll(1);

            Assert.That(CountTicksWithSameRoll(first, second), Is.LessThan(MAX_MATCHES_OF_INDEPENDENT_ROLLS));
        }

        [Test]
        public void ExtraRollsInOneStream_DoNotShiftAnotherStream()
        {
            int[] alone = new int[SAMPLE_TICKS];
            int[] interleaved = new int[SAMPLE_TICKS];

            for (uint tick = 0u; tick < SAMPLE_TICKS; tick++)
                alone[tick] = default(DeterministicRandom).Range(PatrolKey(WORLD_SEED).WithTick(tick), 0, RANGE_SIZE);

            for (uint tick = 0u; tick < SAMPLE_TICKS; tick++)
            {
                RandomKey attack = new RandomKey(RandomStream.AttackChoice, WORLD_SEED).WithSubject(MOB_NETWORK_ID).WithTick(tick);
                default(DeterministicRandom).Bits(attack);
                default(DeterministicRandom).Bits(attack.WithRoll(1));

                interleaved[tick] = default(DeterministicRandom).Range(PatrolKey(WORLD_SEED).WithTick(tick), 0, RANGE_SIZE);
            }

            Assert.That(interleaved, Is.EqualTo(alone));
        }

        [Test]
        public void Fractions_AreUniformOverConsecutiveTicks()
        {
            const int SAMPLES = 100000;
            const int BUCKETS = 20;
            const double CHI_SQUARE_LIMIT = 43.8;

            int[] counts = new int[BUCKETS];

            for (uint tick = 0u; tick < SAMPLES; tick++)
            {
                float fraction = default(DeterministicRandom).Fraction(PatrolKey(WORLD_SEED).WithTick(tick));
                counts[(int)(fraction * BUCKETS)]++;
            }

            double expected = (double)SAMPLES / BUCKETS;
            double chiSquare = 0.0;

            foreach (int count in counts)
                chiSquare += (count - expected) * (count - expected) / expected;

            Assert.That(chiSquare, Is.LessThan(CHI_SQUARE_LIMIT));
        }

        [Test]
        public void Range_StaysInsideAndReachesEveryValue()
        {
            const int MIN = 3;
            const int MAX_EXCLUSIVE = 8;

            bool[] seen = new bool[MAX_EXCLUSIVE - MIN];

            for (uint tick = 0u; tick < SAMPLE_TICKS; tick++)
            {
                int value = default(DeterministicRandom).Range(PatrolKey(WORLD_SEED).WithTick(tick), MIN, MAX_EXCLUSIVE);

                Assert.That(value, Is.InRange(MIN, MAX_EXCLUSIVE - 1));
                seen[value - MIN] = true;
            }

            Assert.That(seen, Is.All.True);
        }

        [Test]
        public void Range_OfEmptyInterval_ReturnsItsStart()
        {
            RandomKey key = PatrolKey(WORLD_SEED);

            Assert.That(default(DeterministicRandom).Range(key, 4, 4), Is.EqualTo(4));
            Assert.That(default(DeterministicRandom).Range(key, 4, 2), Is.EqualTo(4));
        }

        [Test]
        public void Chance_OfZeroNeverAndOfOneAlwaysHappens()
        {
            for (uint tick = 0u; tick < SAMPLE_TICKS; tick++)
            {
                RandomKey key = PatrolKey(WORLD_SEED).WithTick(tick);

                Assert.That(default(DeterministicRandom).Chance(key, 0f), Is.False);
                Assert.That(default(DeterministicRandom).Chance(key, 1f), Is.True);
            }
        }

        private RandomKey PatrolKey(int worldSeed)
        {
            return new RandomKey(RandomStream.Patrol, worldSeed).WithSubject(MOB_NETWORK_ID);
        }

        private int CountTicksWithSameRoll(RandomKey left, RandomKey right)
        {
            int matches = 0;

            for (uint tick = 0u; tick < SAMPLE_TICKS; tick++)
            {
                int leftValue = default(DeterministicRandom).Range(left.WithTick(tick), 0, RANGE_SIZE);
                int rightValue = default(DeterministicRandom).Range(right.WithTick(tick), 0, RANGE_SIZE);

                if (leftValue == rightValue)
                    matches++;
            }

            return matches;
        }
    }
}
