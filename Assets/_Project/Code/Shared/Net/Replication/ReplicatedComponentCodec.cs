using System;
using Entitas;

namespace _Project.Code.Shared.Net.Replication
{
    internal abstract class ReplicatedComponentCodec
    {
        protected ReplicatedComponentCodec(Type type, int encodedLength)
        {
            Type = type;
            EncodedLength = encodedLength;
        }

        public Type Type { get; }

        public int EncodedLength { get; }

        public abstract void Write(ReplicationWriter writer, IComponent component);

        public abstract void Read(ReplicationReader reader, IComponent component);

        public void Skip(ReplicationReader reader)
        {
            reader.Skip(EncodedLength);
        }
    }
}
