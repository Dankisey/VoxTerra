using System.Collections.Generic;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{

    public interface IChunkResidencySource
    {
        int RadiusChunks { get; }

        bool RequiresMesh { get; }

        bool RequiresPathGraph { get; }

        void CollectCenters(List<float3> destination);
    }
}
