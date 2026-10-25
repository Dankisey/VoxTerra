using System;
using System.Collections.Generic;

namespace _Project.Code.Shared.Net.Replication
{
    public sealed class ReplicatedComponentCatalog
    {
        private readonly ReplicatedComponentCodec[] _codecs;
        private readonly int[] _indices;

        public ReplicatedComponentCatalog()
        {
            _codecs = new GeneratedReplicationCodecs().CreateByComponentIndex();
            ReplicatedComponentCodec[] codecs = _codecs;
            List<int> indices = new List<int>();

            for (int index = 0; index < codecs.Length; index++)
            {
                if (codecs[index] != null)
                    indices.Add(index);
            }

            _indices = indices.ToArray();
        }

        public int ComponentCount => _codecs.Length;

        public ulong SchemaFingerprint => GeneratedReplicationCodecs.SCHEMA_FINGERPRINT;

        public IReadOnlyList<int> SortedIndexes => _indices;

        public bool IsReplicated(int index)
        {
            bool isInRange = index >= 0 && index < _codecs.Length;

            return isInRange && _codecs[index] != null;
        }

        internal ReplicatedComponentCodec CodecOf(int index)
        {
            if (IsReplicated(index) == false)
                throw new InvalidOperationException($"Replication packet contains component #{index} without [Replicated]: do server and client builds use different code?"
                );
            return _codecs[index];
        }
    }
}
