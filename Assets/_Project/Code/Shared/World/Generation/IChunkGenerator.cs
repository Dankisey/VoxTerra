using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{
    /// <summary>
    /// Планировщик генерации чанка: ставит задание, которое заполняет массив типов блоков.
    /// </summary>
    /// <remarks>
    /// Интерфейс здесь — managed, а сама генерация живёт в struct-задании. Разделение
    /// вынужденное: Burst не диспетчеризует вызовы через интерфейс, поэтому выбор
    /// реализации обязан происходить при планировании, а не внутри задания.
    ///
    /// Генератор отдаёт распакованный массив на <c>CHUNK_VOLUME</c> байт — по типу блока
    /// на воксель. Палитру строит и упаковывает хранилище, чтобы вся битовая работа
    /// осталась в одном месте.
    /// </remarks>
    public interface IChunkGenerator
    {
        JobHandle Schedule(int3 chunkCoordinate, int seed, TerrainParams terrain, NativeArray<byte> blocks, JobHandle dependency);
    }
}
