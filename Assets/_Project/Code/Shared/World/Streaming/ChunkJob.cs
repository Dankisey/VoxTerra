using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{

    public readonly struct ChunkJob
    {
        public readonly int3 Coordinate;
        public readonly JobHandle Handle;
        public readonly int Buffer;

        public ChunkJob(int3 coordinate, JobHandle handle, int buffer)
        {
            Coordinate = coordinate;
            Handle = handle;
            Buffer = buffer;
        }
    }
}
