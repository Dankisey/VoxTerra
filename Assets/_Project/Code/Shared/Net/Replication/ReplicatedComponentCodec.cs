using System;
using Entitas;

namespace _Project.Code.Shared.Net.Replication
{
    /// <summary>Как поля одного реплицируемого компонента пишутся в пакет и читаются обратно.</summary>
    /// <remarks>
    /// У флага полей нет: его наличие и есть значение, и в пакете от него остаётся только номер.
    /// Наследников пишет генератор исходников (Tools/ReplicationGenerator) по полям компонента,
    /// с прямыми вызовами записи и чтения — без отражения и упаковки.
    /// </remarks>
    internal abstract class ReplicatedComponentCodec
    {
        protected ReplicatedComponentCodec(Type type, int encodedLength)
        {
            Type = type;
            EncodedLength = encodedLength;
        }

        public Type Type { get; }

        /// <summary>Сколько байт занимают поля компонента в пакете; у флага — ноль.</summary>
        public int EncodedLength { get; }

        public abstract void Write(ReplicationWriter writer, IComponent component);

        public abstract void Read(ReplicationReader reader, IComponent component);

        /// <summary>Перешагивает значение, которое получателю не нужно, не создавая компонент.</summary>
        public void Skip(ReplicationReader reader)
        {
            reader.Skip(EncodedLength);
        }
    }
}
