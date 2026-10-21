using Unity.Mathematics;

namespace _Project.Code.Shared.World
{

    public interface IWorld : IBlockReader
    {
        bool IsResident(int3 chunkCoordinate);
    }
}
