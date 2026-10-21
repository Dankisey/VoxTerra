using Unity.Mathematics;

namespace _Project.Code.Shared.World
{

    public interface IBlockReader
    {
        BlockType GetBlock(int3 worldPosition);

        bool IsSolid(int3 worldPosition);
    }
}
