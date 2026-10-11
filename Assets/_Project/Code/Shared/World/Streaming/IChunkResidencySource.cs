using System.Collections.Generic;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{
    /// <summary>Вокруг чего мир обязан быть прогружен.</summary>
    /// <remarks>Позиции складываются в переданный список: сбор идёт каждый кадр, и новый список был бы мусором.</remarks>
    public interface IChunkResidencySource
    {
        int RadiusChunks { get; }

        bool RequiresMesh { get; }

        /// <summary>Только серверу.</summary>
        bool RequiresPathGraph { get; }

        void CollectCenters(List<float3> destination);
    }
}
