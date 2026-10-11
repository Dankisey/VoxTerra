using UnityEngine;

namespace _Project.Code.Shared.World
{
    /// <remarks>
    /// Радиуса выгрузки отдельным числом нет — гистерезис прибавляется к радиусу каждого центра: общее число
    /// заставило бы выделенный сервер с маленьким радиусом держать во много раз больше чанков, чем ему нужно.
    /// </remarks>
    [CreateAssetMenu(fileName = "WorldSettings", menuName = "CubePG/World Settings")]
    public sealed class WorldSettings : ScriptableObject
    {
        [Header("Generation")]
        [Tooltip("Seed of the world. The same seed must build the same world on every machine. Zero picks a random one when the server starts.")]
        [SerializeField] private int _seed = 12345;

        [Header("Radii, in chunks")]
        [Tooltip("Radius around a player the server must hold real block data for, so collisions are correct. Strictly smaller than the visual radius: the player must not be able to run past the data.")]
        [SerializeField, Min(1)] private int _simulationRadiusChunks = 2;

        [Tooltip("Radius around the camera the client builds meshes for. This is the draw distance.")]
        [SerializeField, Min(1)] private int _visualRadiusChunks = 8;

        [Tooltip("Extra radius a chunk must fall outside of before it is unloaded. Without the gap chunks load and unload every step across a border.")]
        [SerializeField, Min(1)] private int _unloadHysteresisChunks = 2;

        [Tooltip("Radius within which chunks below the surface are meshed too. Beyond it only the surface is built, because nobody can see a cave from there.")]
        [SerializeField, Min(1)] private int _undergroundMeshRadiusChunks = 3;

        [Header("Per frame pipeline budget")]
        [Tooltip("How many chunk generation jobs may be scheduled in one frame.")]
        [SerializeField, Min(1)] private int _generationJobsPerFrame = 8;

        [Tooltip("How many meshing jobs may be scheduled in one frame.")]
        [SerializeField, Min(1)] private int _meshJobsPerFrame = 4;

        [Tooltip("How many finished meshes may be uploaded to the GPU in one frame. The most expensive step of the three, so keep it lowest.")]
        [SerializeField, Min(1)] private int _meshUploadsPerFrame = 2;

        [Tooltip("How many chunks may start building the path graph in one frame. Only the server builds it, and only around players.")]
        [SerializeField, Min(1)] private int _pathGraphJobsPerFrame = 2;

        [Header("Memory")]
        [Tooltip("How many chunks the store keeps room for. Must cover the unload radius around every resident centre at once.")]
        [SerializeField, Min(1)] private int _chunkSlotCapacity = 3072;

        [Header("Rendering")]
        [Tooltip("Material for the solid part of a chunk. Reads its colour from the vertex colour.")]
        [SerializeField] private Material _chunkMaterial;

        [Tooltip("Material for the water submesh of a chunk. Transparent, and also reads the vertex colour.")]
        [SerializeField] private Material _waterMaterial;

        [Header("Updraft")]
        [Tooltip("Streaks that show where the updraft wind blows. Only the look.")]
        [SerializeField] private UpdraftVisualSettings _updraft = new UpdraftVisualSettings();

        public int Seed => _seed;

        public int SimulationRadiusChunks => _simulationRadiusChunks;

        public int VisualRadiusChunks => _visualRadiusChunks;

        public int UnloadHysteresisChunks => _unloadHysteresisChunks;

        public int UndergroundMeshRadiusChunks => _undergroundMeshRadiusChunks;

        public int GenerationJobsPerFrame => _generationJobsPerFrame;

        public int MeshJobsPerFrame => _meshJobsPerFrame;

        public int MeshUploadsPerFrame => _meshUploadsPerFrame;

        public int PathGraphJobsPerFrame => _pathGraphJobsPerFrame;

        /// <summary>Неоднородные чанки, по одному на слот.</summary>
        /// <remarks>
        /// Резидентна область <see cref="VisualRadiusChunks"/> плюс <see cref="UnloadHysteresisChunks"/> на всю высоту мира,
        /// однородные слота не занимают. Ошибка хранилища о нехватке слотов — сигнал поднять число.
        /// </remarks>
        public int ChunkSlotCapacity => _chunkSlotCapacity;

        /// <summary>Один на всех — иначе SRP Batcher не собирает чанки в пакет.</summary>
        public Material ChunkMaterial => _chunkMaterial;

        public Material WaterMaterial => _waterMaterial;

        public UpdraftVisualSettings Updraft => _updraft;
    }
}
