using System;
using Entitas;

namespace _Project.Code.Shared.Net.Replication
{
    /// <summary>Кодек компонента, собранный отражением на старте: поля читаются и пишутся через FieldInfo.</summary>
    internal sealed class ReflectedComponentCodec : ReplicatedComponentCodec
    {
        private readonly ReplicatedFieldCodec[] _fields;

        public ReflectedComponentCodec(Type type, ReplicatedFieldCodec[] fields)
            : base(type, ReplicatedCodecBuilder.LengthOf(fields))
        {
            _fields = fields;
        }

        public override void Write(ReplicationWriter writer, IComponent component)
        {
            foreach (ReplicatedFieldCodec field in _fields)
                field.Codec.Write(writer, field.Field.GetValue(component));
        }

        public override void Read(ReplicationReader reader, IComponent component)
        {
            foreach (ReplicatedFieldCodec field in _fields)
                field.Field.SetValue(component, field.Codec.Read(reader));
        }
    }
}
