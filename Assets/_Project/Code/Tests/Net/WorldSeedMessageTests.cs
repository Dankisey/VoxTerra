using System;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World.Generation;
using FishNet.Serializing;
using NUnit.Framework;

namespace _Project.Code.Tests.Net
{
    /// <summary>
    /// Сообщение о сиде: параметры рельефа обязаны пережить дорогу до клиента без потерь.
    /// </summary>
    /// <remarks>
    /// Проверка не формальная. Ландшафт по сети не едет: клиент строит мир сам из этих
    /// чисел, и потерянное при сериализации поле означает не «неточность», а другой мир
    /// у клиента и сервера. Заметно это станет уже в игре и будет выглядеть как баг физики.
    ///
    /// Сериализатор написан руками и полями по одному, поэтому забыть поле легко —
    /// этот тест и есть страховка от такой забывчивости. Числа здесь взяты не по умолчанию,
    /// а нарочно другие: тест с дефолтными значениями прошёл бы и на пустой структуре.
    /// </remarks>
    [TestFixture]
    public sealed class WorldSeedMessageTests
    {
        private const int SEED = -987654321;
        private const int GENERATOR_VERSION = 7;

        [Test]
        public void WorldSeedMessage_SurvivesSerializationWithEveryTerrainField()
        {
            WorldSeedMessage sent = new WorldSeedMessage(SEED, GENERATOR_VERSION, DistinctTerrain());

            WorldSeedMessage received = RoundTrip(sent);

            Assert.That(received.Seed, Is.EqualTo(sent.Seed));
            Assert.That(received.GeneratorVersion, Is.EqualTo(sent.GeneratorVersion));
            AssertTerrainEqual(received.Terrain, sent.Terrain);
        }

        [Test]
        public void TerrainParams_Default_SurvivesSerialization()
        {
            WorldSeedMessage sent = new WorldSeedMessage(SEED, GENERATOR_VERSION, TerrainParams.Default);

            AssertTerrainEqual(RoundTrip(sent).Terrain, TerrainParams.Default);
        }

        /// <summary>Параметры, у которых каждое поле отличается от соседних и от значения по умолчанию.</summary>
        private static TerrainParams DistinctTerrain()
        {
            return new TerrainParams
            {
                SeaLevel = 11,
                BaseHeight = 22,
                Amplitude = 33,
                BedrockHeight = 44,
                SoilDepth = 55,
                Octaves = 6,
                Lacunarity = 1.25f,
                Gain = 0.375f,
                TerrainScale = 1f / 128f,
                CaveOctaves = 7,
                CaveScale = 1f / 32f,
                CaveVerticalSquash = 3.5f,
                CaveThreshold = 0.625f,
                CaveMinY = 8,
                CaveSurfaceMargin = 9,
                TestCourse = TestCourse.ON
            };
        }

        private static WorldSeedMessage RoundTrip(WorldSeedMessage message)
        {
            Writer writer = new Writer();
            writer.WriteWorldSeedMessage(message);

            ArraySegment<byte> bytes = writer.GetArraySegment();
            Reader reader = new Reader(bytes, null);

            return reader.ReadWorldSeedMessage();
        }

        private static void AssertTerrainEqual(TerrainParams actual, TerrainParams expected)
        {
            Assert.That(actual.SeaLevel, Is.EqualTo(expected.SeaLevel), nameof(expected.SeaLevel));
            Assert.That(actual.BaseHeight, Is.EqualTo(expected.BaseHeight), nameof(expected.BaseHeight));
            Assert.That(actual.Amplitude, Is.EqualTo(expected.Amplitude), nameof(expected.Amplitude));
            Assert.That(actual.BedrockHeight, Is.EqualTo(expected.BedrockHeight), nameof(expected.BedrockHeight));
            Assert.That(actual.SoilDepth, Is.EqualTo(expected.SoilDepth), nameof(expected.SoilDepth));
            Assert.That(actual.Octaves, Is.EqualTo(expected.Octaves), nameof(expected.Octaves));
            Assert.That(actual.Lacunarity, Is.EqualTo(expected.Lacunarity), nameof(expected.Lacunarity));
            Assert.That(actual.Gain, Is.EqualTo(expected.Gain), nameof(expected.Gain));
            Assert.That(actual.TerrainScale, Is.EqualTo(expected.TerrainScale), nameof(expected.TerrainScale));
            Assert.That(actual.CaveOctaves, Is.EqualTo(expected.CaveOctaves), nameof(expected.CaveOctaves));
            Assert.That(actual.CaveScale, Is.EqualTo(expected.CaveScale), nameof(expected.CaveScale));
            Assert.That(actual.CaveVerticalSquash, Is.EqualTo(expected.CaveVerticalSquash), nameof(expected.CaveVerticalSquash));
            Assert.That(actual.CaveThreshold, Is.EqualTo(expected.CaveThreshold), nameof(expected.CaveThreshold));
            Assert.That(actual.CaveMinY, Is.EqualTo(expected.CaveMinY), nameof(expected.CaveMinY));
            Assert.That(actual.CaveSurfaceMargin, Is.EqualTo(expected.CaveSurfaceMargin), nameof(expected.CaveSurfaceMargin));
            Assert.That(actual.TestCourse, Is.EqualTo(expected.TestCourse), nameof(expected.TestCourse));
        }
    }
}
