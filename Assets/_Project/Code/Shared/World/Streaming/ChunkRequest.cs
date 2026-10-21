using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{

    public readonly struct ChunkRequest
    {
        public readonly int3 Coordinate;
        public readonly int Priority;
        public readonly bool NeedsMesh;

        public readonly bool NeedsPathGraph;

        public ChunkRequest(int3 coordinate, int priority, bool needsMesh, bool needsPathGraph)
        {
            Coordinate = coordinate;
            Priority = priority;
            NeedsMesh = needsMesh;
            NeedsPathGraph = needsPathGraph;
        }
    }
}
