using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Editor.Poses.Stands
{
    /// <summary>Ровная каменная земля, верх которой на нуле: опора для позы в окне предпросмотра.</summary>
    public sealed class PoseStandGround : IWorld
    {
        private const int UNDERWATER_HEIGHT = 8;

        public bool HasWater { get; set; }

        public bool IsUnderWater { get; set; }

        public bool IsResident(int3 chunkCoordinate)
        {
            return true;
        }

        public BlockType GetBlock(int3 position)
        {
            if (IsSolid(position))
                return BlockType.Stone;

            int waterHeight = IsUnderWater ? UNDERWATER_HEIGHT : 0;

            return HasWater && position.y < waterHeight ? BlockType.Water : BlockType.Air;
        }

        public bool IsSolid(int3 position)
        {
            return position.y < 0;
        }
    }
}
