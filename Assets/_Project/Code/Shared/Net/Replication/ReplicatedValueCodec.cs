using System;
using System.Reflection;

namespace _Project.Code.Shared.Net.Replication
{
    /// <summary>Как записать и прочитать значение одного типа: два делегата, собранных один раз на старте.</summary>
    /// <remarks>Значение приходит упакованным: поле компонента читается отражением, и тип известен только в рантайме.</remarks>
    internal sealed class ReplicatedValueCodec
    {
        public readonly Action<ReplicationWriter, object> Write;
        public readonly Func<ReplicationReader, object> Read;

        public ReplicatedValueCodec(Action<ReplicationWriter, object> write, Func<ReplicationReader, object> read)
        {
            Write = write;
            Read = read;
        }
    }

    /// <summary>Поле вместе с тем, как его значение едет по сети.</summary>
    internal readonly struct ReplicatedFieldCodec
    {
        public readonly FieldInfo Field;
        public readonly ReplicatedValueCodec Codec;

        public ReplicatedFieldCodec(FieldInfo field, ReplicatedValueCodec codec)
        {
            Field = field;
            Codec = codec;
        }
    }
}
