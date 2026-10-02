using _Project.Code.Shared.World.Generation;
using FishNet.Serializing;

namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Сериализация <see cref="WorldSeedMessage"/> и <see cref="TerrainParams"/> для сети.
    /// </summary>
    /// <remarks>
    /// Написана руками по той же причине, что и сериализатор ввода: поля сообщения
    /// объявлены <c>readonly</c>, и сгенерированный читатель не смог бы их присвоить.
    ///
    /// FishNet находит эти методы по имени: <c>Write&lt;Имя типа&gt;</c> и <c>Read&lt;Имя типа&gt;</c>.
    /// Переименование сломает сериализацию молча, на этапе кодогенерации.
    ///
    /// Поля рельефа пишутся по одному, а не блоком памяти: порядок и состав здесь обязаны
    /// быть видны глазами. Добавил поле в <see cref="TerrainParams"/> — допиши его тут,
    /// иначе клиент получит ноль и построит другой мир, не сказав об этом ни слова.
    /// </remarks>
    public static class WorldSeedMessageSerializer
    {
        public static void WriteWorldSeedMessage(this Writer writer, WorldSeedMessage value)
        {
            writer.WriteInt32(value.Seed);
            writer.WriteInt32(value.GeneratorVersion);
            writer.WriteTerrainParams(value.Terrain);
        }

        public static WorldSeedMessage ReadWorldSeedMessage(this Reader reader)
        {
            int seed = reader.ReadInt32();
            int generatorVersion = reader.ReadInt32();
            TerrainParams terrain = reader.ReadTerrainParams();

            return new WorldSeedMessage(seed, generatorVersion, terrain);
        }

        public static void WriteTerrainParams(this Writer writer, TerrainParams value)
        {
            writer.WriteInt32(value.SeaLevel);
            writer.WriteInt32(value.BaseHeight);
            writer.WriteInt32(value.Amplitude);
            writer.WriteInt32(value.BedrockHeight);
            writer.WriteInt32(value.SoilDepth);
            writer.WriteInt32(value.Octaves);
            writer.WriteSingle(value.Lacunarity);
            writer.WriteSingle(value.Gain);
            writer.WriteSingle(value.TerrainScale);
            writer.WriteInt32(value.CaveOctaves);
            writer.WriteSingle(value.CaveScale);
            writer.WriteSingle(value.CaveVerticalSquash);
            writer.WriteSingle(value.CaveThreshold);
            writer.WriteInt32(value.CaveMinY);
            writer.WriteInt32(value.CaveSurfaceMargin);
            writer.WriteInt32(value.TestCourse);
        }

        public static TerrainParams ReadTerrainParams(this Reader reader)
        {
            return new TerrainParams
            {
                SeaLevel = reader.ReadInt32(),
                BaseHeight = reader.ReadInt32(),
                Amplitude = reader.ReadInt32(),
                BedrockHeight = reader.ReadInt32(),
                SoilDepth = reader.ReadInt32(),
                Octaves = reader.ReadInt32(),
                Lacunarity = reader.ReadSingle(),
                Gain = reader.ReadSingle(),
                TerrainScale = reader.ReadSingle(),
                CaveOctaves = reader.ReadInt32(),
                CaveScale = reader.ReadSingle(),
                CaveVerticalSquash = reader.ReadSingle(),
                CaveThreshold = reader.ReadSingle(),
                CaveMinY = reader.ReadInt32(),
                CaveSurfaceMargin = reader.ReadInt32(),
                TestCourse = reader.ReadInt32()
            };
        }
    }
}
