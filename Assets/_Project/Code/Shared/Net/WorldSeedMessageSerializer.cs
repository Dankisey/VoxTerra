using FishNet.Serializing;

namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Сериализация <see cref="WorldSeedMessage"/> для сети.
    /// </summary>
    /// <remarks>
    /// Написана руками по той же причине, что и сериализатор ввода: поля сообщения
    /// объявлены <c>readonly</c>, и сгенерированный читатель не смог бы их присвоить.
    ///
    /// FishNet находит эти методы по имени: <c>Write&lt;Имя типа&gt;</c> и <c>Read&lt;Имя типа&gt;</c>.
    /// Переименование сломает сериализацию молча, на этапе кодогенерации.
    /// </remarks>
    public static class WorldSeedMessageSerializer
    {
        public static void WriteWorldSeedMessage(this Writer writer, WorldSeedMessage value)
        {
            writer.WriteInt32(value.Seed);
            writer.WriteInt32(value.GeneratorVersion);
        }

        public static WorldSeedMessage ReadWorldSeedMessage(this Reader reader)
        {
            int seed = reader.ReadInt32();
            int generatorVersion = reader.ReadInt32();

            return new WorldSeedMessage(seed, generatorVersion);
        }
    }
}
