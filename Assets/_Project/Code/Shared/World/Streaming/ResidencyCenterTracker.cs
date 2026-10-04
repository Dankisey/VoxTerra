using System.Collections.Generic;
using _Project.Code.Shared.World.Chunks;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{
    /// <summary>Собирает центры резидентности со всех источников и замечает, что они сменили чанк.</summary>
    /// <remarks>
    /// Полный пересчёт резидентности идёт только когда хоть один центр сменил чанк:
    /// он строит несколько тысяч записей, и делать это каждый кадр расточительно.
    /// </remarks>
    public sealed class ResidencyCenterTracker
    {
        private readonly IReadOnlyList<IChunkResidencySource> _sources;
        private readonly List<float3> _positions = new List<float3>();
        private readonly List<ResidencyCenter> _current = new List<ResidencyCenter>();
        private readonly List<ResidencyCenter> _previous = new List<ResidencyCenter>();

        public ResidencyCenterTracker(IReadOnlyList<IChunkResidencySource> sources)
        {
            _sources = sources;
        }

        public IReadOnlyList<ResidencyCenter> Current => _current;

        public void Collect()
        {
            _current.Clear();

            for (int i = 0; i < _sources.Count; i++)
                CollectFrom(_sources[i]);
        }

        public bool HaveMoved()
        {
            if (_current.Count != _previous.Count)
                return true;

            for (int i = 0; i < _current.Count; i++)
            {
                if (IsSameCenter(_current[i], _previous[i]) == false)
                    return true;
            }

            return false;
        }

        public void RememberCurrent()
        {
            _previous.Clear();
            _previous.AddRange(_current);
        }

        private static bool IsSameCenter(ResidencyCenter first, ResidencyCenter second)
        {
            return math.all(first.ChunkCoordinate == second.ChunkCoordinate)
                && first.RadiusChunks == second.RadiusChunks
                && first.RequiresMesh == second.RequiresMesh
                && first.RequiresPathGraph == second.RequiresPathGraph;
        }

        private void CollectFrom(IChunkResidencySource source)
        {
            _positions.Clear();
            source.CollectCenters(_positions);

            for (int i = 0; i < _positions.Count; i++)
            {
                int3 block = (int3)math.floor(_positions[i]);
                int3 chunkCoordinate = ChunkCoordinates.ToChunk(block);

                _current.Add(
                    new ResidencyCenter(chunkCoordinate, source.RadiusChunks, source.RequiresMesh)
                        .WithPathGraph(source.RequiresPathGraph)
                );
            }
        }
    }
}
