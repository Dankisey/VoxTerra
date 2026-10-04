using Unity.Mathematics;

namespace _Project.Code.Shared.World
{
    /// <summary>Чтение блоков — то, что нужно столкновениям и поиску пути.</summary>
    /// <remarks>
    /// Отдельно от <see cref="IWorld"/> ради заданий Burst: в них мир читает структура
    /// <see cref="Chunks.ChunkBlockReader"/>, а не сервис. Код, обобщённый по этому интерфейсу,
    /// один и тот же у движения в системах и у поиска пути в задании.
    /// </remarks>
    public interface IBlockReader
    {
        BlockType GetBlock(int3 worldPosition);

        bool IsSolid(int3 worldPosition);
    }
}
