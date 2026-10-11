using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{
    /// <summary>Ставит задание, которое заполняет распакованный массив: по типу блока на воксель.</summary>
    /// <remarks>Burst не диспетчеризует вызовы через интерфейс, поэтому реализация выбирается при планировании, а не в задании.</remarks>
    public interface IChunkGenerator
    {
        JobHandle Schedule(int3 chunkCoordinate, int seed, TerrainParams terrain, NativeArray<byte> blocks, JobHandle dependency);
    }
}
