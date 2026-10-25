using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Stage
{
    // The stepper reads support from this flat floor instead of the game world.
    public sealed class StageGround : IWorld
    {
        private readonly int _floorTop;

        public StageGround(int floorTop)
        {
            _floorTop = floorTop;
        }

        public bool IsResident(int3 chunkCoordinate)
        {
            return true;
        }

        public BlockType GetBlock(int3 worldPosition)
        {
            return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
        }

        public bool IsSolid(int3 worldPosition)
        {
            return worldPosition.y < _floorTop;
        }
    }
}
