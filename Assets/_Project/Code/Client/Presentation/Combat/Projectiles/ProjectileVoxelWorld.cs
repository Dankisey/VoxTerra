using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Combat.Projectiles
{
    /// <summary>Косметика видит известные блоки, не подставляя стену вместо отсутствующего чанка.</summary>
    internal sealed class ProjectileVoxelWorld : IWorld
    {
        private readonly IWorld _world;

        public ProjectileVoxelWorld(IWorld world)
        {
            _world = world;
        }

        public BlockType GetBlock(int3 worldPosition)
        {
            return _world.GetBlock(worldPosition);
        }

        public bool IsSolid(int3 worldPosition)
        {
            int3 chunk = ChunkCoordinates.ToChunk(worldPosition);
            bool isOutsideWorld = worldPosition.y < 0 || worldPosition.y >= WorldConstants.WORLD_HEIGHT_BLOCKS;
            bool hasKnownBlock = isOutsideWorld || _world.IsResident(chunk);

            return hasKnownBlock && _world.IsSolid(worldPosition);
        }

        public bool IsResident(int3 chunkCoordinate)
        {
            return _world.IsResident(chunkCoordinate);
        }
    }
}
