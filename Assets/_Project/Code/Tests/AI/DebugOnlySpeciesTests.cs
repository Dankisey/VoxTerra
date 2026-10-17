using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class DebugOnlySpeciesTests
    {
        private const ushort WORLD_SPECIES_ID = 1;
        private const ushort DEBUG_SPECIES_ID = 4;
        private const int SEED = 77;
        private const int COLUMNS = 400;

        private MobSettings _settings;
        private MobSpeciesDefinition _world;
        private MobSpeciesDefinition _debugOnly;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _world = MobSpeciesDefinition.Create(WORLD_SPECIES_ID, null);
            _debugOnly = MobSpeciesDefinition.Create(DEBUG_SPECIES_ID, null);
            _settings.AddSpeciesForAuthoring(_world);
            _settings.AddDebugOnlySpeciesForAuthoring(_debugOnly);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_world);
            Object.DestroyImmediate(_debugOnly);
        }

        [Test]
        public void DebugOnlySpecies_IsKnownByIdButNeverPickedForTheWorld()
        {
            Assert.That(_settings.SpeciesById(DEBUG_SPECIES_ID), Is.SameAs(_debugOnly), "появившийся по клавише моб находит свой вид");

            for (int column = 0; column < COLUMNS; column++)
            {
                MobSpawnKey camp = new MobSpawnKey(SEED, new int2(column, -column), MobSpawnKind.Camp, 0);
                MobSpawnKey wanderer = new MobSpawnKey(SEED, new int2(column, column), MobSpawnKind.Wanderer, 0);

                Assert.That(MobSpawnLayout.SpeciesIdOf(camp, _settings.Species), Is.EqualTo(WORLD_SPECIES_ID));
                Assert.That(MobSpawnLayout.SpeciesIdOf(wanderer, _settings.Species), Is.EqualTo(WORLD_SPECIES_ID));
            }
        }
    }
}
