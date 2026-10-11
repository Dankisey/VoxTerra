using System;
using Entitas;

namespace _Project.Code.Shared.Net.Replication
{
    /// <summary>Как поля одного реплицируемого компонента пишутся в пакет и читаются обратно.</summary>
    /// <remarks>Наследников пишет генератор исходников (Tools/ReplicationGenerator).</remarks>
    internal abstract class ReplicatedComponentCodec
    {
        protected ReplicatedComponentCodec(Type type, int encodedLength)
        {
            Type = type;
            EncodedLength = encodedLength;
        }

        public Type Type { get; }

        /// <summary>У флага ноль: его наличие и есть значение.</summary>
        public int EncodedLength { get; }

        public abstract void Write(ReplicationWriter writer, IComponent component);

        public abstract void Read(ReplicationReader reader, IComponent component);

        public void Skip(ReplicationReader reader)
        {
            reader.Skip(EncodedLength);
        }
    }
}
