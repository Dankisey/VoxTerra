using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.AI
{
    /// <summary>Повторяемые лагеря, независимость от порядка загрузки и полная идентичность места появления.</summary>
    [TestFixture]
    public sealed class MobSpawnLayoutTests
    {
        private const int WORLD_SEED = 77;
        private const int OTHER_WORLD_SEED = 78;
        private const int SAMPLE_WIDTH = 64;
        private const int SPECIES_SAMPLE_COUNT = 128;
        private const int MIN_CAMP_MOBS = 6;
        private const int MAX_CAMP_MOBS = 8;
        private const int RESPAWN_TICKS = 27000;
        private const float MIN_SPACING_TOLERANCE = 0.0001f;

        private MobSettings _mobSettings;
        private MobSpawnSettings _settings;
        private MobSpeciesDefinition _firstSpecies;
        private MobSpeciesDefinition _secondSpecies;
        private MobSpeciesDefinition _thirdSpecies;
        private List<MobSpeciesDefinition> _species;
        private List<string> _errors;

        [SetUp]
        public void SetUp()
        {
            _mobSettings = ScriptableObject.CreateInstance<MobSettings>();
            _settings = _mobSettings.Spawning;
            _firstSpecies = MobSpeciesDefinition.Create(9, null);
            _secondSpecies = MobSpeciesDefinition.Create(2, null);
            _thirdSpecies = MobSpeciesDefinition.Create(5, null);
            _species = new List<MobSpeciesDefinition> { _firstSpecies, _secondSpecies, _thirdSpecies };
            _errors = new List<string>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_mobSettings);
            Object.DestroyImmediate(_firstSpecies);
            Object.DestroyImmediate(_secondSpecies);
            Object.DestroyImmediate(_thirdSpecies);
        }

        [Test]
        public void Defaults_UseAcceptedCampSizeAndFifteenMinuteRespawn()
        {
            Assert.That(_settings.IsEnabled, Is.True);
            Assert.That(_settings.MinCampMobs, Is.EqualTo(MIN_CAMP_MOBS));
            Assert.That(_settings.MaxCampMobs, Is.EqualTo(MAX_CAMP_MOBS));
            Assert.That(_settings.RespawnTicks, Is.EqualTo(RESPAWN_TICKS));
            Assert.That(Validate(), Is.True, string.Join("\n", _errors));
        }

        [Test]
        public void SameSeedAndColumn_RepeatLayoutRegardlessOfQueryOrder()
        {
            const int COLUMN_COUNT = 128;
            bool[] camps = new bool[COLUMN_COUNT];
            bool[] wanderers = new bool[COLUMN_COUNT];
            int[] sizes = new int[COLUMN_COUNT];
            float2[] positions = new float2[COLUMN_COUNT];
            ushort[] species = new ushort[COLUMN_COUNT];

            for (int index = 0; index < COLUMN_COUNT; index++)
            {
                int2 column = new int2(index - COLUMN_COUNT, index);
                MobSpawnKey key = new MobSpawnKey(WORLD_SEED, column, MobSpawnKind.Camp, 0);
                camps[index] = MobSpawnLayout.HasCamp(WORLD_SEED, column, _settings);
                wanderers[index] = MobSpawnLayout.HasWanderer(WORLD_SEED, column, _settings);
                sizes[index] = MobSpawnLayout.CampSize(WORLD_SEED, column, _settings);
                positions[index] = MobSpawnLayout.ColumnOf(key, _settings);
                species[index] = MobSpawnLayout.SpeciesIdOf(key, _species);
            }

            for (int index = COLUMN_COUNT - 1; index >= 0; index--)
            {
                int2 column = new int2(index - COLUMN_COUNT, index);
                MobSpawnKey key = new MobSpawnKey(WORLD_SEED, column, MobSpawnKind.Camp, 0);

                Assert.That(MobSpawnLayout.HasCamp(WORLD_SEED, column, _settings), Is.EqualTo(camps[index]));
                Assert.That(MobSpawnLayout.HasWanderer(WORLD_SEED, column, _settings), Is.EqualTo(wanderers[index]));
                Assert.That(MobSpawnLayout.CampSize(WORLD_SEED, column, _settings), Is.EqualTo(sizes[index]));
                Assert.That(MobSpawnLayout.ColumnOf(key, _settings), Is.EqualTo(positions[index]));
                Assert.That(MobSpawnLayout.SpeciesIdOf(key, _species), Is.EqualTo(species[index]));
            }
        }

        [Test]
        public void DifferentSeeds_ChooseDifferentCampLocationsAndPresence()
        {
            bool hasDifferentPresence = false;
            bool hasDifferentPosition = false;

            for (int index = 0; index < SPECIES_SAMPLE_COUNT; index++)
            {
                int2 column = new int2(index, -index);
                MobSpawnKey first = new MobSpawnKey(WORLD_SEED, column, MobSpawnKind.Camp, 0);
                MobSpawnKey second = new MobSpawnKey(OTHER_WORLD_SEED, column, MobSpawnKind.Camp, 0);
                hasDifferentPresence |= MobSpawnLayout.HasCamp(WORLD_SEED, column, _settings)
                    != MobSpawnLayout.HasCamp(OTHER_WORLD_SEED, column, _settings);
                hasDifferentPosition |= MobSpawnLayout.ColumnOf(first, _settings).Equals(MobSpawnLayout.ColumnOf(second, _settings)) == false;
            }

            Assert.That(hasDifferentPresence, Is.True);
            Assert.That(hasDifferentPosition, Is.True);
        }

        [Test]
        public void DefaultChances_LeaveMostColumnsEmptyAndWanderersRarerThanCamps()
        {
            int camps = 0;
            int wanderers = 0;

            for (int x = -SAMPLE_WIDTH / 2; x < SAMPLE_WIDTH / 2; x++)
            {
                for (int z = -SAMPLE_WIDTH / 2; z < SAMPLE_WIDTH / 2; z++)
                {
                    int2 column = new int2(x, z);

                    if (MobSpawnLayout.HasCamp(WORLD_SEED, column, _settings))
                        camps++;

                    if (MobSpawnLayout.HasWanderer(WORLD_SEED, column, _settings))
                        wanderers++;
                }
            }

            const int MIN_CAMP_SAMPLE = 160;
            const int MAX_CAMP_SAMPLE = 370;
            const int MIN_WANDERER_SAMPLE = 10;
            const int MAX_WANDERER_SAMPLE = 80;

            Assert.That(camps, Is.InRange(MIN_CAMP_SAMPLE, MAX_CAMP_SAMPLE));
            Assert.That(wanderers, Is.InRange(MIN_WANDERER_SAMPLE, MAX_WANDERER_SAMPLE));
            Assert.That(wanderers, Is.LessThan(camps));
        }

        [TestCase(-1, -2)]
        [TestCase(-17, 6)]
        [TestCase(0, 0)]
        public void CampSlots_StayInTheirHomeColumnAndKeepConfiguredSpacing(int chunkX, int chunkZ)
        {
            int2 column = new int2(chunkX, chunkZ);
            float2 origin = new float2(chunkX, chunkZ) * WorldConstants.CHUNK_SIZE;
            int count = MobSpawnLayout.CampSize(WORLD_SEED, column, _settings);
            List<float2> positions = new List<float2>();

            for (ushort slot = 0; slot < count; slot++)
            {
                MobSpawnKey key = new MobSpawnKey(WORLD_SEED, column, MobSpawnKind.Camp, slot);
                float2 position = MobSpawnLayout.ColumnOf(key, _settings);

                Assert.That(position.x, Is.GreaterThanOrEqualTo(origin.x));
                Assert.That(position.y, Is.GreaterThanOrEqualTo(origin.y));
                Assert.That(position.x, Is.LessThan(origin.x + WorldConstants.CHUNK_SIZE));
                Assert.That(position.y, Is.LessThan(origin.y + WorldConstants.CHUNK_SIZE));

                foreach (float2 other in positions)
                    Assert.That(math.distance(position, other), Is.GreaterThanOrEqualTo(_settings.MobSpacing - MIN_SPACING_TOLERANCE));

                positions.Add(position);
            }
        }

        [Test]
        public void CampSize_UsesBothInclusiveConfiguredBounds()
        {
            HashSet<int> sizes = new HashSet<int>();

            for (int index = 0; index < SPECIES_SAMPLE_COUNT; index++)
            {
                int count = MobSpawnLayout.CampSize(WORLD_SEED, new int2(index, -index), _settings);

                Assert.That(count, Is.InRange(MIN_CAMP_MOBS, MAX_CAMP_MOBS));
                sizes.Add(count);
            }

            Assert.That(sizes, Does.Contain(MIN_CAMP_MOBS));
            Assert.That(sizes, Does.Contain(MAX_CAMP_MOBS));
        }

        [Test]
        public void LargestCampCount_FitsSlotsWithoutOverflow()
        {
            _settings.WithCampMobs(ushort.MaxValue, ushort.MaxValue);
            int2 column = new int2(-1, 2);
            MobSpawnKey key = new MobSpawnKey(WORLD_SEED, column, MobSpawnKind.Camp, ushort.MaxValue - 1);

            Assert.That(MobSpawnLayout.CampSize(WORLD_SEED, column, _settings), Is.EqualTo(ushort.MaxValue));
            Assert.That(math.all(math.isfinite(MobSpawnLayout.ColumnOf(key, _settings))), Is.True);
            Assert.That(Validate(), Is.True, string.Join("\n", _errors));
        }

        [Test]
        public void CatalogOrder_DoesNotChangeSpeciesOrMutateTheList()
        {
            MobSpeciesDefinition[] before = _species.ToArray();
            List<MobSpeciesDefinition> reversed = new List<MobSpeciesDefinition>(_species);
            reversed.Reverse();
            HashSet<ushort> chosen = new HashSet<ushort>();

            for (int index = 0; index < SPECIES_SAMPLE_COUNT; index++)
            {
                MobSpawnKey key = new MobSpawnKey(WORLD_SEED, new int2(index, -index), MobSpawnKind.Camp, 0);
                ushort id = MobSpawnLayout.SpeciesIdOf(key, _species);
                chosen.Add(id);

                Assert.That(MobSpawnLayout.SpeciesIdOf(key, reversed), Is.EqualTo(id));
            }

            CollectionAssert.AreEqual(before, _species);
            Assert.That(chosen.Count, Is.EqualTo(_species.Count));
        }

        [Test]
        public void EverySlotOfOneCamp_UsesOneSpecies()
        {
            int2 column = new int2(-7, 9);
            MobSpawnKey first = new MobSpawnKey(WORLD_SEED, column, MobSpawnKind.Camp, 0);
            ushort species = MobSpawnLayout.SpeciesIdOf(first, _species);
            int count = MobSpawnLayout.CampSize(WORLD_SEED, column, _settings);

            for (ushort slot = 1; slot < count; slot++)
            {
                MobSpawnKey key = new MobSpawnKey(WORLD_SEED, column, MobSpawnKind.Camp, slot);

                Assert.That(MobSpawnLayout.SpeciesIdOf(key, _species), Is.EqualTo(species));
            }
        }

        [Test]
        public void EmptyCatalog_ReturnsNoSpecies()
        {
            MobSpawnKey key = new MobSpawnKey(WORLD_SEED, int2.zero, MobSpawnKind.Camp, 0);

            Assert.That(MobSpawnLayout.SpeciesIdOf(key, null), Is.Zero);
            Assert.That(MobSpawnLayout.SpeciesIdOf(key, new List<MobSpeciesDefinition>()), Is.Zero);
        }

        [TestCase(0f, false)]
        [TestCase(1f, true)]
        public void ProbabilityEndpoints_ChooseNoColumnsOrAllColumns(float chance, bool isPresent)
        {
            _settings.WithCampChance(chance).WithWandererChance(chance);

            for (int index = 0; index < SPECIES_SAMPLE_COUNT; index++)
            {
                int2 column = new int2(index, -index);

                Assert.That(MobSpawnLayout.HasCamp(WORLD_SEED, column, _settings), Is.EqualTo(isPresent));
                Assert.That(MobSpawnLayout.HasWanderer(WORLD_SEED, column, _settings), Is.EqualTo(isPresent));
            }
        }

        [Test]
        public void DisabledSpawning_ChoosesNoCampOrWanderer()
        {
            _settings.WithEnabled(false).WithCampChance(1f).WithWandererChance(1f);

            Assert.That(MobSpawnLayout.HasCamp(WORLD_SEED, int2.zero, _settings), Is.False);
            Assert.That(MobSpawnLayout.HasWanderer(WORLD_SEED, int2.zero, _settings), Is.False);
            Assert.That(Validate(), Is.True, string.Join("\n", _errors));
        }

        [Test]
        public void KeyEquality_KeepsSeedBothCoordinatesKindAndSlot()
        {
            MobSpawnKey original = new MobSpawnKey(WORLD_SEED, new int2(-1, 2), MobSpawnKind.Camp, 0);
            List<MobSpawnKey> keys = new List<MobSpawnKey>
            {
                original,
                new MobSpawnKey(OTHER_WORLD_SEED, original.Column, original.Kind, original.Slot),
                new MobSpawnKey(original.Seed, new int2(-2, 2), original.Kind, original.Slot),
                new MobSpawnKey(original.Seed, new int2(-1, 3), original.Kind, original.Slot),
                new MobSpawnKey(original.Seed, original.Column, MobSpawnKind.Wanderer, original.Slot),
                new MobSpawnKey(original.Seed, original.Column, original.Kind, 1)
            };

            Assert.That(new HashSet<MobSpawnKey>(keys).Count, Is.EqualTo(keys.Count));

            for (int index = 1; index < keys.Count; index++)
            {
                Assert.That(original.Equals(keys[index]), Is.False);
                Assert.That(original.CompareTo(keys[index]), Is.Not.Zero);
            }

            MobSpawnKey copy = new MobSpawnKey(original.Seed, original.Column, original.Kind, original.Slot);

            Assert.That(original == copy, Is.True);
            Assert.That(original != copy, Is.False);
            Assert.That(original.Equals((object)copy), Is.True);
            Assert.That(original.GetHashCode(), Is.EqualTo(copy.GetHashCode()));
            Assert.That(original.CompareTo(copy), Is.Zero);
        }

        [Test]
        public void HashCollision_DoesNotMergeDifferentSpawnKeys()
        {
            const int FIRST_COLLIDING_COLUMN = 98926;
            const int SECOND_COLLIDING_COLUMN = 128194;
            MobSpawnKey first = new MobSpawnKey(WORLD_SEED, new int2(FIRST_COLLIDING_COLUMN), MobSpawnKind.Camp, 0);
            MobSpawnKey second = new MobSpawnKey(WORLD_SEED, new int2(SECOND_COLLIDING_COLUMN), MobSpawnKind.Camp, 0);
            Dictionary<MobSpawnKey, int> entries = new Dictionary<MobSpawnKey, int> { [first] = 1, [second] = 2 };

            Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
            Assert.That(first.Equals(second), Is.False);
            Assert.That(first.CompareTo(second), Is.Not.Zero);
            Assert.That(entries.Count, Is.EqualTo(2));
            Assert.That(entries[first], Is.EqualTo(1));
            Assert.That(entries[second], Is.EqualTo(2));
        }

        [Test]
        public void KeyOrdering_IsStableBySeedColumnKindAndSlot()
        {
            List<MobSpawnKey> ordered = new List<MobSpawnKey>
            {
                new MobSpawnKey(-1, new int2(9, 9), MobSpawnKind.Wanderer, 9),
                new MobSpawnKey(0, new int2(-1, 2), MobSpawnKind.Camp, 1),
                new MobSpawnKey(0, new int2(-1, 2), MobSpawnKind.Wanderer, 0),
                new MobSpawnKey(0, new int2(0, -1), MobSpawnKind.Camp, 0),
                new MobSpawnKey(0, new int2(0, 0), MobSpawnKind.Camp, 0),
                new MobSpawnKey(0, new int2(0, 0), MobSpawnKind.Camp, 1)
            };
            List<MobSpawnKey> shuffled = new List<MobSpawnKey>(ordered);
            shuffled.Reverse();
            shuffled.Sort();

            CollectionAssert.AreEqual(ordered, shuffled);
        }

        [TestCase("CampChance", -0.1f)]
        [TestCase("CampChance", 1.1f)]
        [TestCase("CampChance", float.NaN)]
        [TestCase("CampChance", float.PositiveInfinity)]
        [TestCase("WandererChance", -0.1f)]
        [TestCase("WandererChance", 1.1f)]
        [TestCase("WandererChance", float.NaN)]
        [TestCase("WandererChance", float.NegativeInfinity)]
        [TestCase("MobSpacing", 0f)]
        [TestCase("MobSpacing", -1f)]
        [TestCase("MobSpacing", float.NaN)]
        [TestCase("MobSpacing", float.PositiveInfinity)]
        [TestCase("MinWandererDistance", -1f)]
        [TestCase("MinWandererDistance", float.NaN)]
        [TestCase("MinWandererDistance", float.PositiveInfinity)]
        [TestCase("ViewAngleDegrees", -1f)]
        [TestCase("ViewAngleDegrees", 361f)]
        [TestCase("ViewAngleDegrees", float.NaN)]
        [TestCase("ViewAngleDegrees", float.PositiveInfinity)]
        public void InvalidFloatSetting_IsRejectedEvenWhenSpawningDisabled(string setting, float value)
        {
            _settings.WithEnabled(false);

            switch (setting)
            {
                case "CampChance":
                    _settings.WithCampChance(value);
                    break;

                case "WandererChance":
                    _settings.WithWandererChance(value);
                    break;

                case "MobSpacing":
                    _settings.WithMobSpacing(value);
                    break;

                case "MinWandererDistance":
                    _settings.WithMinWandererDistance(value);
                    break;

                case "ViewAngleDegrees":
                    _settings.WithViewAngleDegrees(value);
                    break;
            }

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Is.Not.Empty);
        }

        [TestCase(0, 8)]
        [TestCase(-1, 8)]
        [TestCase(6, 5)]
        [TestCase(1, 65536)]
        public void InvalidCampCount_IsRejected(int minimum, int maximum)
        {
            _settings.WithCampMobs(minimum, maximum);

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains("размера лагеря"));
        }

        [TestCase(0, 1, 1)]
        [TestCase(-1, 1, 1)]
        [TestCase(1, 0, 1)]
        [TestCase(1, -1, 1)]
        [TestCase(1, 1, 0)]
        [TestCase(1, 1, -1)]
        public void NonPositiveTicksOrBudget_IsRejected(int respawnTicks, int intervalTicks, int budget)
        {
            _settings.WithRespawnTicks(respawnTicks).WithCheckIntervalTicks(intervalTicks).WithMaxSpawnsPerCheck(budget);

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Is.Not.Empty);
        }

        [TestCase(0f)]
        [TestCase(360f)]
        public void ValidLimits_AcceptInclusiveProbabilitiesAnglesAndZeroMinimumDistance(float angle)
        {
            _settings.WithCampChance(0f).WithWandererChance(1f).WithCampMobs(1, ushort.MaxValue)
                .WithMinWandererDistance(0f).WithViewAngleDegrees(angle).WithRespawnTicks(1)
                .WithCheckIntervalTicks(1).WithMaxSpawnsPerCheck(1);

            Assert.That(Validate(), Is.True, string.Join("\n", _errors));
        }

        [Test]
        public void MissingSpawnSettings_IsRejected()
        {
            _mobSettings.SetSpawningForAuthoring(null);

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains("появления мобов"));
        }

        private bool Validate()
        {
            return MobSettingsValidator.TryValidate(_mobSettings, null, _errors);
        }
    }
}
