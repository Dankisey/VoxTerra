using Unity.Mathematics;

namespace _Project.Code.Shared.World
{
    /// <summary>Всё, что симуляция знает о воксельном мире.</summary>
    public interface IWorld : IBlockReader
    {
        bool IsResident(int3 chunkCoordinate);
    }
}
