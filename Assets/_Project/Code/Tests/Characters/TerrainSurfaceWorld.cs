using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using Unity.Mathematics;

namespace _Project.Code.Tests.Characters
{
    /// <summary>Мир из настоящего генератора рельефа, только поверхность: камень под ней, вода до уровня моря.</summary>
    /// <remarks>
    /// Пещер нет сознательно: летящему и шагающему нужна поверхность, а пещеры считаются трёхмерным
    /// шумом и тормозили бы прогон. Высота колонны кэшируется — её спрашивают десятки раз за кадр.
    /// </remarks>
    public sealed class TerrainSurfaceWorld : IWorld
    {
        private readonly Dictionary<int2, int> _surfaceByColumn = new Dictionary<int2, int>();
        private readonly int _seed;
        private readonly TerrainParams _terrain;

        public TerrainSurfaceWorld(int seed, TerrainParams terrain)
        {
            _seed = seed;
            _terrain = terrain;
        }

        /// <summary>Высота верхнего блока колонны, над которым воздух или вода.</summary>
        public int SurfaceHeightAt(int x, int z)
        {
            int2 column = new int2(x, z);

            if (_surfaceByColumn.TryGetValue(column, out int surface))
                return surface;

            surface = TerrainShape.SurfaceHeight(new float2(x, z), _seed, _terrain);
            _surfaceByColumn.Add(column, surface);

            return surface;
        }

        public BlockType GetBlock(int3 worldPosition)
        {
            int surface = SurfaceHeightAt(worldPosition.x, worldPosition.z);

            return TerrainShape.BlockAt(worldPosition.y, surface, _terrain);
        }

        public bool IsSolid(int3 worldPosition)
        {
            BlockType block = GetBlock(worldPosition);

            return block != BlockType.Air && block != BlockType.Water;
        }

        public bool IsResident(int3 chunkCoordinate)
        {
            return true;
        }
    }
}
