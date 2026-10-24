using System;
using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Net.Replication
{
    public static class ReplicatedChangeApplier
    {
        private static readonly int[] _nothingSkipped = Array.Empty<int>();

        public static IReadOnlyList<int> NothingSkipped => _nothingSkipped;

        public static void Apply(
            ArraySegment<byte> packet,
            GameEntity entity,
            ReplicatedComponentCatalog catalog,
            IReadOnlyList<int> skipped
        )
        {
            ReplicationReader reader = new ReplicationReader(packet);

            while (reader.IsAtEnd == false)
            {
                int index = reader.ReadUInt16();
                ReplicationOperation operation = (ReplicationOperation)reader.ReadByte();
                ReplicatedComponentCodec codec = catalog.CodecOf(index);
                bool isSkipped = Contains(skipped, index);

                if (operation == ReplicationOperation.Removed)
                {
                    Remove(entity, index, isSkipped);

                    continue;
                }

                if (isSkipped)
                {
                    codec.Skip(reader);

                    continue;
                }

                IComponent component = entity.CreateComponent(index, codec.Type);
                codec.Read(reader, component);
                entity.ReplaceComponent(index, component);
            }
        }

        private static void Remove(GameEntity entity, int index, bool isSkipped)
        {
            bool canRemove = isSkipped == false && entity.HasComponent(index);

            if (canRemove)
                entity.RemoveComponent(index);
        }

        private static bool Contains(IReadOnlyList<int> indices, int index)
        {
            for (int position = 0; position < indices.Count; position++)
            {
                if (indices[position] == index)
                    return true;
            }

            return false;
        }
    }
}
