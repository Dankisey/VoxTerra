using System;
using Entitas;

namespace _Project.Code.Shared.Net.Replication
{
    /// <summary>Как поля одного реплицируемого компонента пишутся в пакет и читаются обратно.</summary>
    /// <remarks>У флага полей нет: его наличие и есть значение, и в пакете от него остаётся только номер.</remarks>
    internal sealed class ReplicatedComponentCodec
    {
        private readonly ReplicatedFieldCodec[] _fields;

        public ReplicatedComponentCodec(Type type, ReplicatedFieldCodec[] fields)
        {
            Type = type;
            _fields = fields;
            EncodedLength = ReplicatedCodecBuilder.LengthOf(fields);
        }

        public Type Type { get; }

        /// <summary>Сколько байт занимают поля компонента в пакете; у флага — ноль.</summary>
        public int EncodedLength { get; }

        public void Write(ReplicationWriter writer, IComponent component)
        {
            foreach (ReplicatedFieldCodec field in _fields)
                field.Codec.Write(writer, field.Field.GetValue(component));
        }

        public void Read(ReplicationReader reader, IComponent component)
        {
            foreach (ReplicatedFieldCodec field in _fields)
                field.Field.SetValue(component, field.Codec.Read(reader));
        }

        /// <summary>Перешагивает значение, которое получателю не нужно, не создавая компонент.</summary>
        public void Skip(ReplicationReader reader)
        {
            reader.Skip(EncodedLength);
        }
    }
}
