using System.Collections.Generic;
using _Project.Code.Shared.World.Meshing;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{
    /// <summary>У каких чанков есть показанный меш и какие из этих мешей устарели.</summary>
    /// <remarks>
    /// Меш устаревает, когда рядом приходит новый чанк: строился он при нерезидентном
    /// соседе, а тот отвечал камнем.
    /// </remarks>
    public sealed class ChunkMeshRegistry
    {
        private readonly IChunkMeshSink _sink;
        private readonly HashSet<int3> _meshedChunks = new HashSet<int3>();
        private readonly HashSet<int3> _outdatedMeshes = new HashSet<int3>();
        private readonly List<int3> _unwantedMeshes = new List<int3>();

        public ChunkMeshRegistry(IChunkMeshSink sink)
        {
            _sink = sink;
        }

        public int MeshedCount => _meshedChunks.Count;

        public bool IsMeshed(int3 chunkCoordinate)
        {
            return _meshedChunks.Contains(chunkCoordinate);
        }

        public bool IsUpToDate(int3 chunkCoordinate)
        {
            return _meshedChunks.Contains(chunkCoordinate) && _outdatedMeshes.Contains(chunkCoordinate) == false;
        }

        public void MarkOutdated(int3 chunkCoordinate)
        {
            _outdatedMeshes.Add(chunkCoordinate);
        }

        /// <summary>Снимает пометку «устарел»: меш этого чанка уже строится заново.</summary>
        public void ClearOutdated(int3 chunkCoordinate)
        {
            _outdatedMeshes.Remove(chunkCoordinate);
        }

        public void Show(
            int3 chunkCoordinate,
            NativeArray<ChunkVertex> vertices,
            NativeArray<int> indices,
            NativeArray<int> waterIndices
        )
        {
            _sink.Submit(chunkCoordinate, vertices, indices, waterIndices);
            _meshedChunks.Add(chunkCoordinate);
        }

        /// <summary>Чанк без единой грани: показывать нечего, но меш у него считается актуальным.</summary>
        public void ShowEmpty(int3 chunkCoordinate)
        {
            _sink.Hide(chunkCoordinate);
            _meshedChunks.Add(chunkCoordinate);
            _outdatedMeshes.Remove(chunkCoordinate);
        }

        public void Forget(int3 chunkCoordinate)
        {
            _outdatedMeshes.Remove(chunkCoordinate);

            if (_meshedChunks.Remove(chunkCoordinate))
                _sink.Hide(chunkCoordinate);
        }

        public void ForgetUnwanted(ChunkResidencyPolicy policy)
        {
            _unwantedMeshes.Clear();

            foreach (int3 coordinate in _meshedChunks)
            {
                if (policy.TryGet(coordinate, out ChunkRequest request) == false || request.NeedsMesh == false)
                    _unwantedMeshes.Add(coordinate);
            }

            for (int i = 0; i < _unwantedMeshes.Count; i++)
                Forget(_unwantedMeshes[i]);
        }
    }
}
