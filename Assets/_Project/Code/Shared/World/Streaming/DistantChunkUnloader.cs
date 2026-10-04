using System.Collections.Generic;
using _Project.Code.Shared.World.Chunks;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{
    /// <summary>Выгружает чанки, ушедшие за радиус выгрузки всех центров.</summary>
    /// <remarks>
    /// Это единственное место, которое освобождает слоты хранилища. Чанк, по которому бежит
    /// задание, не выгружается: освобождение его данных роняет процесс в нативном коде.
    ///
    /// Радиус выгрузки строго больше радиуса самого центра — на величину гистерезиса.
    /// Без этого зазора чанк на границе грузился бы и выгружался на каждом шаге игрока.
    /// </remarks>
    public sealed class DistantChunkUnloader
    {
        private readonly ChunkStore _store;
        private readonly ChunkStages _stages;
        private readonly ChunkMeshRegistry _meshes;
        private readonly ChunkPathGraphPipeline _pathGraph;
        private readonly ResidencyCenterTracker _centers;
        private readonly int _unloadHysteresis;
        private readonly List<int3> _residentChunks = new List<int3>();

        private bool _isUnloadRequested;

        public DistantChunkUnloader(
            ChunkStore store,
            ChunkStages stages,
            ChunkMeshRegistry meshes,
            ChunkPathGraphPipeline pathGraph,
            ResidencyCenterTracker centers,
            int unloadHysteresis
        )
        {
            _store = store;
            _stages = stages;
            _meshes = meshes;
            _pathGraph = pathGraph;
            _centers = centers;
            _unloadHysteresis = unloadHysteresis;
        }

        public void Request()
        {
            _isUnloadRequested = true;
        }

        public void UnloadIfRequested()
        {
            if (_isUnloadRequested == false)
                return;

            _isUnloadRequested = false;
            _store.CopyResidentCoordinates(_residentChunks);

            for (int i = 0; i < _residentChunks.Count; i++)
            {
                int3 coordinate = _residentChunks[i];

                if (IsInsideUnloadRadius(coordinate))
                    continue;

                // По чанку идёт работа: вернёмся к нему, когда она закончится.
                if (_stages.HasWorkOn(coordinate) || _pathGraph.IsBuilding(coordinate))
                {
                    _isUnloadRequested = true;

                    continue;
                }

                _store.Release(coordinate);
                _meshes.Forget(coordinate);
                _pathGraph.Forget(coordinate);
            }
        }

        private bool IsInsideUnloadRadius(int3 chunkCoordinate)
        {
            IReadOnlyList<ResidencyCenter> centers = _centers.Current;

            for (int i = 0; i < centers.Count; i++)
            {
                ResidencyCenter center = centers[i];
                int limit = center.RadiusChunks + _unloadHysteresis;
                int distance = math.max(
                    math.abs(chunkCoordinate.x - center.ChunkCoordinate.x),
                    math.abs(chunkCoordinate.z - center.ChunkCoordinate.z)
                );

                if (distance <= limit)
                    return true;
            }

            return false;
        }
    }
}
