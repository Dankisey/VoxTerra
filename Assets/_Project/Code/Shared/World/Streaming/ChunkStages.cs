using System.Collections.Generic;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{
    /// <summary>Какое задание сейчас бежит по каждому чанку и нужен ли ещё его результат.</summary>
    /// <remarks>Чанк без заданий здесь не числится вовсе.</remarks>
    public sealed class ChunkStages
    {
        private readonly Dictionary<int3, ChunkStage> _stageByChunk = new Dictionary<int3, ChunkStage>();
        private readonly List<int3> _unwantedChunks = new List<int3>();

        public bool HasWorkOn(int3 chunkCoordinate)
        {
            return _stageByChunk.ContainsKey(chunkCoordinate);
        }

        public bool IsMeshing(int3 chunkCoordinate)
        {
            return _stageByChunk.TryGetValue(chunkCoordinate, out ChunkStage stage) && stage == ChunkStage.Meshing;
        }

        public ChunkStage Of(int3 chunkCoordinate)
        {
            return _stageByChunk[chunkCoordinate];
        }

        public void Set(int3 chunkCoordinate, ChunkStage stage)
        {
            _stageByChunk[chunkCoordinate] = stage;
        }

        public void MarkIdle(int3 chunkCoordinate)
        {
            _stageByChunk.Remove(chunkCoordinate);
        }

        /// <summary>
        /// Помечает задания по чанкам, которые больше не нужны: их результат будет выброшен,
        /// но само задание доводится до конца.
        /// </summary>
        /// <remarks>
        /// Прервать задание нельзя, а освободить буфер, по которому оно бежит, — значит
        /// уронить процесс. Поэтому отмена здесь означает только «результат не понадобится».
        /// </remarks>
        public void AbandonUnwanted(ChunkResidencyPolicy policy)
        {
            _unwantedChunks.Clear();

            foreach (KeyValuePair<int3, ChunkStage> entry in _stageByChunk)
            {
                if (policy.Contains(entry.Key) == false)
                    _unwantedChunks.Add(entry.Key);
            }

            for (int i = 0; i < _unwantedChunks.Count; i++)
                Abandon(_unwantedChunks[i]);
        }

        private void Abandon(int3 chunkCoordinate)
        {
            switch (_stageByChunk[chunkCoordinate])
            {
                case ChunkStage.Generating:
                    _stageByChunk[chunkCoordinate] = ChunkStage.GenerationAbandoned;

                    break;

                case ChunkStage.Meshing:
                    _stageByChunk[chunkCoordinate] = ChunkStage.MeshAbandoned;

                    break;
            }
        }
    }
}
