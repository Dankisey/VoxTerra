using _Project.Code.Shared.World.Generation;
using FishNet.Broadcast;

namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Сид мира, версия генератора и параметры рельефа, которые сервер сообщает клиенту
    /// при подключении.
    /// </summary>
    /// <remarks>
    /// Ландшафт по сети не едет (инвариант 3): клиент получает эти числа и строит мир сам.
    /// Поэтому сообщение обязано доехать <b>до</b> того, как клиент сгенерирует хоть один
    /// чанк, — иначе часть мира будет посчитана от чужих чисел.
    ///
    /// Параметры рельефа едут здесь, а не читаются клиентом из своего ассета, и это
    /// не удобство, а требование инварианта 4: два ассета в двух процессах рано или поздно
    /// разойдутся, и у одного игрока будет дырка там, где у другого земля.
    ///
    /// Версия генератора едет рядом, а не подразумевается: два билда с разными версиями
    /// дают из одного сида разный мир, и выглядит это не как рассинхрон, а как баг физики —
    /// игрок проваливается там, где у соседа земля. Расхождение версий рвёт соединение
    /// с явной ошибкой.
    /// </remarks>
    public readonly struct WorldSeedMessage : IBroadcast
    {
        public readonly int Seed;
        public readonly int GeneratorVersion;
        public readonly TerrainParams Terrain;

        public WorldSeedMessage(int seed, int generatorVersion, TerrainParams terrain)
        {
            Seed = seed;
            GeneratorVersion = generatorVersion;
            Terrain = terrain;
        }
    }
}
