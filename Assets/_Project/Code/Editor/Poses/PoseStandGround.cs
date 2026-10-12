using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Ровная каменная земля, верх которой на нуле: опора для позы в окне предпросмотра.</summary>
    public sealed class PoseStandGround : IWorld
    {
        public bool IsResident(int3 chunkCoordinate)
        {
            return true;
        }

        public BlockType GetBlock(int3 position)
        {
            return IsSolid(position) ? BlockType.Stone : BlockType.Air;
        }

        public bool IsSolid(int3 position)
        {
            return position.y < 0;
        }
    }
}
