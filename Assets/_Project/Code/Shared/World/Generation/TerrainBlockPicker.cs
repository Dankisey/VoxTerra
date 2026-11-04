using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{
    // The base block the generator puts at a world position, before any deltas.
    public readonly struct TerrainBlockPicker
    {
        public BlockType BlockAt(int3 worldPosition, int surfaceHeight, int padHeight, int seed, TerrainParams terrain)
        {
            bool isCourseOn = default(TestCourse).IsOn(terrain);
            bool isOverhang = isCourseOn && default(TestCourse).IsOverhangBlock(worldPosition, padHeight);
            bool isPoolFloor = isCourseOn && default(TestCourse).IsPoolFloor(worldPosition, padHeight);
            bool isGapFloor = isCourseOn && default(TestCourse).IsJumpGapFloor(worldPosition, padHeight);

            if (isOverhang || isPoolFloor || isGapFloor)
                return BlockType.Stone;

            if (isCourseOn && default(TestCourse).IsJumpGap(worldPosition, padHeight))
                return BlockType.Air;

            if (isCourseOn && default(TestCourse).IsPoolWater(worldPosition, padHeight))
                return BlockType.Water;

            BlockType block = default(TerrainShape).BlockAt(worldPosition.y, surfaceHeight, terrain);

            if (block == BlockType.Air && isCourseOn && default(TestCourse).IsUpdraft(worldPosition, padHeight))
                return BlockType.Updraft;

            if (block == BlockType.Air || block == BlockType.Water)
                return block;

            if (default(TerrainShape).IsCaveAt(worldPosition, surfaceHeight, seed, terrain))
                return BlockType.Air;

            return block;
        }
    }
}
