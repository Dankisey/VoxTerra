using Microsoft.CodeAnalysis;

namespace VoxTerra.ReplicationGenerator
{
    internal readonly struct PrimitiveCodec
    {
        public readonly string WriteFormat;
        public readonly string Read;
        public readonly int Length;

        internal PrimitiveCodec(string writeFormat, string read, int length)
        {
            WriteFormat = writeFormat;
            Read = read;
            Length = length;
        }

    }
}
