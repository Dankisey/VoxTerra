using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobSpawnLayoutTests
    {
        private const int WORLD_SEED = 77;
        private const int OTHER_WORLD_SEED = 78;
        private const int SAMPLE_WIDTH = 64;
        private const int SPECIES_SAMPLE_COUNT = 128;
        private const int SINGLE_MIN = 6;
        private const int SINGLE_MAX = 8;
        private const int SINGLE_WEIGHT = 3;
        private const int MIXED_MIN = 4;
        private const int MIXED_MAX = 6;
        private const int MIXED_WEIGHT = 1;
        private const int RESPAWN_TICKS = 27000;
        private const float MIN_SPACING_TOLERANCE = 0.0001f;

        private MobSettings _mobSettings;
        private MobSpawnSettings _settings;
        private MobSpeciesDefinition _firstSpecies;
        private MobSpeciesDefinition _secondSpecies;
        private MobSpeciesDefinition _leaderSpecies;
        private MobCampDefinition _single;
        private MobCampDefinition _mixed;
        private List<string> _errors;
        private readonly MobCampDefinition.MobCampDefinitionCreator _mobCampDefinitionCreator;
        private readonly MobSettingsValidator _mobSettingsValidator;
        private readonly MobSpawnLayout _mobSpawnLayout;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobSpawnLayoutTests()
        {
            _mobCampDefinitionCreator = _testComposition.Get<MobCampDefinition.MobCampDefinitionCreator>();
            _mobSettingsValidator = _testComposition.Get<MobSettingsValidator>();
            _mobSpawnLayout = _testComposition.Get<MobSpawnLayout>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _mobSettings = ScriptableObject.CreateInstance<MobSettings>();
            _settings = _mobSettings.Spawning;
            _firstSpecies = _mobSpeciesDefinitionCreator.Create(9, null);
            _secondSpecies = _mobSpeciesDefinitionCreator.Create(2, null);
            _leaderSpecies = _mobSpeciesDefinitionCreator.Create(5, null);
            _single = _mobCampDefinitionCreator.Create(new MobCampGroup(SINGLE_MIN, SINGLE_MAX, new MobSpeciesChance(_firstSpecies)))
                .WithWeight(SINGLE_WEIGHT);
            _mixed = _mobCampDefinitionCreator.Create(new MobCampGroup(MIXED_MIN, MIXED_MAX, new MobSpeciesChance(_firstSpecies), new MobSpeciesChance(_secondSpecies))
                )
                .WithWeight(MIXED_WEIGHT)
                .WithLeader(_leaderSpecies, 1f);
            _settings.WithCamps(_single, _mixed)
                .WithWanderers(new MobSpeciesChance(_firstSpecies), new MobSpeciesChance(_secondSpecies));
            _errors = new List<string>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_mobSettings);
            Object.DestroyImmediate(_firstSpecies);
            Object.DestroyImmediate(_secondSpecies);
            Object.DestroyImmediate(_leaderSpecies);
            Object.DestroyImmediate(_single);
            Object.DestroyImmediate(_mixed);
        }

        [Test]
        public void Defaults_UseFifteenMinuteRespawn()
        {
            Assert.That(_settings.IsEnabled, Is.True);
            Assert.That(_settings.RespawnTicks, Is.EqualTo(RESPAWN_TICKS));
            ClearPopulations();
            Assert.That(Validate(), Is.True, string.Join("\n", _errors));
        }

        [Test]
        public void SameSeedAndColumn_RepeatLayoutRegardlessOfQueryOrder()
        {
            const int COLUMN_COUNT = 128;
            const ushort CHECKED_SLOT = 1;
            bool[] camps = new bool[COLUMN_COUNT];
            bool[] wanderers = new bool[COLUMN_COUNT];
            MobCampDefinition[] compositions = new MobCampDefinition[COLUMN_COUNT];
            int[] sizes = new int[COLUMN_COUNT];
            float2[] positions = new float2[COLUMN_COUNT];
            MobSpeciesDefinition[] species = new MobSpeciesDefinition[COLUMN_COUNT];

            for (int index = 0; index < COLUMN_COUNT; index++)
            {
                int2 column = new int2(index - COLUMN_COUNT, index);
                MobSpawnKey key = new MobSpawnKey(WORLD_SEED, column, MobSpawnKind.Camp, CHECKED_SLOT);
                camps[index] = _mobSpawnLayout.HasCamp(WORLD_SEED, column, _settings);
                wanderers[index] = _mobSpawnLayout.HasWanderer(WORLD_SEED, column, _settings);
                compositions[index] = _mobSpawnLayout.CampOf(WORLD_SEED, column, _settings);
                sizes[index] = _mobSpawnLayout.CampSize(WORLD_SEED, column, compositions[index]);
                positions[index] = _mobSpawnLayout.ColumnOf(key, _settings);
                species[index] = _mobSpawnLayout.SlotOf(key, compositions[index]).Species;
            }

            for (int index = COLUMN_COUNT - 1; index >= 0; index--)
            {
                int2 column = new int2(index - COLUMN_COUNT, index);
                MobSpawnKey key = new MobSpawnKey(WORLD_SEED, column, MobSpawnKind.Camp, CHECKED_SLOT);
                MobCampDefinition camp = _mobSpawnLayout.CampOf(WORLD_SEED, column, _settings);

                Assert.That(_mobSpawnLayout.HasCamp(WORLD_SEED, column, _settings), Is.EqualTo(camps[index]));
                Assert.That(_mobSpawnLayout.HasWanderer(WORLD_SEED, column, _settings), Is.EqualTo(wanderers[index]));
                Assert.That(camp, Is.SameAs(compositions[index]));
                Assert.That(_mobSpawnLayout.CampSize(WORLD_SEED, column, camp), Is.EqualTo(sizes[index]));
                Assert.That(_mobSpawnLayout.ColumnOf(key, _settings), Is.EqualTo(positions[index]));
                Assert.That(_mobSpawnLayout.SlotOf(key, camp).Species, Is.SameAs(species[index]));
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
                hasDifferentPresence |= _mobSpawnLayout.HasCamp(WORLD_SEED, column, _settings)
                    != _mobSpawnLayout.HasCamp(OTHER_WORLD_SEED, column, _settings);
                hasDifferentPosition |= _mobSpawnLayout.ColumnOf(first, _settings).Equals(_mobSpawnLayout.ColumnOf(second, _settings)) == false;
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

                    if (_mobSpawnLayout.HasCamp(WORLD_SEED, column, _settings))
                        camps++;

                    if (_mobSpawnLayout.HasWanderer(WORLD_SEED, column, _settings))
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
            int count = _mobSpawnLayout.CampSize(WORLD_SEED, column, _mobSpawnLayout.CampOf(WORLD_SEED, column, _settings));
            List<float2> positions = new List<float2>();

            for (ushort slot = 0; slot < count; slot++)
            {
                MobSpawnKey key = new MobSpawnKey(WORLD_SEED, column, MobSpawnKind.Camp, slot);
                float2 position = _mobSpawnLayout.ColumnOf(key, _settings);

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
        public void CampSize_UsesBothInclusiveBoundsOfItsLine()
        {
            HashSet<int> sizes = new HashSet<int>();

            for (int index = 0; index < SPECIES_SAMPLE_COUNT; index++)
            {
                int count = _mobSpawnLayout.CampSize(WORLD_SEED, new int2(index, -index), _single);

                Assert.That(count, Is.InRange(SINGLE_MIN, SINGLE_MAX));
                sizes.Add(count);
            }

            Assert.That(sizes, Does.Contain(SINGLE_MIN));
            Assert.That(sizes, Does.Contain(SINGLE_MAX));
        }

        [Test]
        public void LargestCampCount_FitsSlotsWithoutOverflow()
        {
            MobCampDefinition huge = _mobCampDefinitionCreator.Create(new MobCampGroup(ushort.MaxValue, ushort.MaxValue, new MobSpeciesChance(_firstSpecies)));
            _settings.WithCamps(huge);
            int2 column = new int2(-1, 2);
            MobSpawnKey key = new MobSpawnKey(WORLD_SEED, column, MobSpawnKind.Camp, ushort.MaxValue - 1);

            Assert.That(_mobSpawnLayout.CampSize(WORLD_SEED, column, huge), Is.EqualTo(ushort.MaxValue));
            Assert.That(math.all(math.isfinite(_mobSpawnLayout.ColumnOf(key, _settings))), Is.True);
            Object.DestroyImmediate(huge);
        }

        [Test]
        public void CampWeights_PickCompositionsInProportion()
        {
            const int SAMPLE_COUNT = 4000;
            const int MIN_MIXED = 850;
            const int MAX_MIXED = 1150;
            int mixed = 0;

            for (int index = 0; index < SAMPLE_COUNT; index++)
            {
                MobCampDefinition camp = _mobSpawnLayout.CampOf(WORLD_SEED, new int2(index, index * 7), _settings);

                Assert.That(camp, Is.Not.Null);

                if (camp == _mixed)
                    mixed++;
            }

            Assert.That(mixed, Is.InRange(MIN_MIXED, MAX_MIXED), "Weight 1 versus 3 gives about a quarter of camps");
        }

        [Test]
        public void MixedCamp_PutsTheLeaderFirstAndMembersFromTheirLine()
        {
            HashSet<MobSpeciesDefinition> members = new HashSet<MobSpeciesDefinition>();

            for (int index = 0; index < SPECIES_SAMPLE_COUNT; index++)
            {
                int2 column = new int2(-index, index);
                int count = _mobSpawnLayout.CampSize(WORLD_SEED, column, _mixed);
                MobCampSlot leader = _mobSpawnLayout.SlotOf(new MobSpawnKey(WORLD_SEED, column, MobSpawnKind.Camp, 0), _mixed);

                Assert.That(count, Is.InRange(MIXED_MIN + 1, MIXED_MAX + 1), "The leader adds a slot beyond the row");
                Assert.That(leader.IsLeader, Is.True);
                Assert.That(leader.Species, Is.SameAs(_leaderSpecies));

                for (ushort slot = 1; slot < count; slot++)
                {
                    MobCampSlot place = _mobSpawnLayout.SlotOf(new MobSpawnKey(WORLD_SEED, column, MobSpawnKind.Camp, slot), _mixed);

                    Assert.That(place.IsLeader, Is.False);
                    Assert.That(place.Species, Is.SameAs(_firstSpecies).Or.SameAs(_secondSpecies));
                    members.Add(place.Species);
                }
            }

            Assert.That(members.Count, Is.EqualTo(2), "Each slot chooses its own species");
        }

        [Test]
        public void LeaderChance_DecidesWhetherTheCampHasALeader()
        {
            int withLeader = 0;
            _mixed.WithLeader(_leaderSpecies, 0.5f);

            for (int index = 0; index < SPECIES_SAMPLE_COUNT; index++)
            {
                MobSpawnKey first = new MobSpawnKey(WORLD_SEED, new int2(index, 3 * index), MobSpawnKind.Camp, 0);

                if (_mobSpawnLayout.SlotOf(first, _mixed).IsLeader)
                    withLeader++;
            }

            Assert.That(withLeader, Is.InRange(1, SPECIES_SAMPLE_COUNT - 1));
            _mixed.WithLeader(_leaderSpecies, 0f);

            for (int index = 0; index < SPECIES_SAMPLE_COUNT; index++)
            {
                MobSpawnKey first = new MobSpawnKey(WORLD_SEED, new int2(index, 0), MobSpawnKind.Camp, 0);

                Assert.That(_mobSpawnLayout.SlotOf(first, _mixed).IsLeader, Is.False);
            }
        }

        [Test]
        public void Wanderers_PickOnlyFromTheirListAndNeverTheLeader()
        {
            HashSet<MobSpeciesDefinition> chosen = new HashSet<MobSpeciesDefinition>();

            for (int index = 0; index < SPECIES_SAMPLE_COUNT; index++)
            {
                MobSpawnKey key = new MobSpawnKey(WORLD_SEED, new int2(index, -index), MobSpawnKind.Wanderer, 0);
                chosen.Add(_mobSpawnLayout.WandererOf(key, _settings));
            }

            CollectionAssert.AreEquivalent(new[] { _firstSpecies, _secondSpecies }, chosen);
        }

        [Test]
        public void EmptyLists_ChooseNoCampAndNoWanderer()
        {
            _settings.WithCamps().WithWanderers();
            MobSpawnKey key = new MobSpawnKey(WORLD_SEED, int2.zero, MobSpawnKind.Wanderer, 0);

            Assert.That(_mobSpawnLayout.CampOf(WORLD_SEED, int2.zero, _settings), Is.Null);
            Assert.That(_mobSpawnLayout.WandererOf(key, _settings), Is.Null);
            Assert.That(Validate(), Is.True, string.Join("\n", _errors));
        }

        [TestCase(0f, false)]
        [TestCase(1f, true)]
        public void ProbabilityEndpoints_ChooseNoColumnsOrAllColumns(float chance, bool isPresent)
        {
            _settings.WithCampChance(chance).WithWandererChance(chance);

            for (int index = 0; index < SPECIES_SAMPLE_COUNT; index++)
            {
                int2 column = new int2(index, -index);

                Assert.That(_mobSpawnLayout.HasCamp(WORLD_SEED, column, _settings), Is.EqualTo(isPresent));
                Assert.That(_mobSpawnLayout.HasWanderer(WORLD_SEED, column, _settings), Is.EqualTo(isPresent));
            }
        }

        [Test]
        public void DisabledSpawning_ChoosesNoCampOrWanderer()
        {
            _settings.WithEnabled(false).WithCampChance(1f).WithWandererChance(1f);
            ClearPopulations();

            Assert.That(_mobSpawnLayout.HasCamp(WORLD_SEED, int2.zero, _settings), Is.False);
            Assert.That(_mobSpawnLayout.HasWanderer(WORLD_SEED, int2.zero, _settings), Is.False);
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

        [TestCase(6, 5)]
        [TestCase(-1, 8)]
        public void InvalidLineCount_IsRejected(int minimum, int maximum)
        {
            _single = Replace(_single,
                _mobCampDefinitionCreator.Create(new MobCampGroup(minimum, maximum, new MobSpeciesChance(_firstSpecies))));
            _settings.WithCamps(_single);

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains("row slot count bounds"));
        }

        [Test]
        public void CampWithoutPlaces_IsRejected()
        {
            _single = Replace(_single, _mobCampDefinitionCreator.Create(new MobCampGroup(0, 0, new MobSpeciesChance(_firstSpecies))));
            _settings.WithCamps(_single);

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains("camp must have from 1"));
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
            _settings.WithCampChance(0f).WithWandererChance(1f)
                .WithMinWandererDistance(0f).WithViewAngleDegrees(angle).WithRespawnTicks(1)
                .WithCheckIntervalTicks(1).WithMaxSpawnsPerCheck(1);
            ClearPopulations();

            Assert.That(Validate(), Is.True, string.Join("\n", _errors));
        }

        [Test]
        public void MissingSpawnSettings_IsRejected()
        {
            _mobSettings.SetSpawningForAuthoring(null);

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains("Mob spawning"));
        }

        // Omit incomplete test populations so validation isolates spawn layout settings.
        private void ClearPopulations()
        {
            _settings.WithCamps().WithWanderers();
        }

        private MobCampDefinition Replace(MobCampDefinition old, MobCampDefinition camp)
        {
            Object.DestroyImmediate(old);

            return camp;
        }

        private bool Validate()
        {
            return _mobSettingsValidator.TryValidate(_mobSettings, null, _errors);
        }
    }
}
