using System;
using System.Collections.Generic;

namespace _Project.Code.Shared.Net.Replication
{
    public sealed class ReplicatedComponentCatalog
    {
        private static readonly Lazy<ReplicatedComponentCatalog> _game =
            new Lazy<ReplicatedComponentCatalog>(() => new ReplicatedComponentCatalog(GeneratedReplicationCodecs.CreateByComponentIndex()));

        private readonly ReplicatedComponentCodec[] _codecs;
        private readonly int[] _indices;

        private ReplicatedComponentCatalog(ReplicatedComponentCodec[] codecs)
        {
            _codecs = codecs;
            List<int> indices = new List<int>();

            for (int index = 0; index < codecs.Length; index++)
            {
                if (codecs[index] != null)
                    indices.Add(index);
            }

            _indices = indices.ToArray();
        }

        public static ReplicatedComponentCatalog Game => _game.Value;

        public int ComponentCount => _codecs.Length;

        public IReadOnlyList<int> Indices => _indices;

        public bool IsReplicated(int index)
        {
            bool isInRange = index >= 0 && index < _codecs.Length;

            return isInRange && _codecs[index] != null;
        }

        internal ReplicatedComponentCodec CodecOf(int index)
        {
            if (IsReplicated(index) == false)
                throw new InvalidOperationException($"В пакете репликации компонент №{index}, который не помечен [Replicated]: сервер и клиент собраны из разного кода?");

            return _codecs[index];
        }
    }
}
