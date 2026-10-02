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
        }

        public Type Type { get; }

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
    }
}
