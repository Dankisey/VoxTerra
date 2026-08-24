using FishNet.Broadcast;

namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Сид мира и версия генератора, которые сервер сообщает клиенту при подключении.
    /// </summary>
    /// <remarks>
    /// Ландшафт по сети не едет (инвариант 3): клиент получает одно это число и строит
    /// мир сам. Поэтому сообщение обязано доехать <b>до</b> того, как клиент сгенерирует
    /// хоть один чанк, — иначе часть мира будет посчитана от чужого сида.
    ///
    /// Версия генератора едет рядом с сидом, а не подразумевается: два билда с разными
    /// версиями дают из одного сида разный мир, и выглядит это не как рассинхрон, а как
    /// баг физики — игрок проваливается там, где у соседа земля. Расхождение версий рвёт
    /// соединение с явной ошибкой.
    /// </remarks>
    public readonly struct WorldSeedMessage : IBroadcast
    {
        public readonly int Seed;
        public readonly int GeneratorVersion;

        public WorldSeedMessage(int seed, int generatorVersion)
        {
            Seed = seed;
            GeneratorVersion = generatorVersion;
        }
    }
}
