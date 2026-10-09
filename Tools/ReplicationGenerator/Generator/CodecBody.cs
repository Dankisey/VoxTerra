using System.Collections.Generic;

namespace CubePG.ReplicationGenerator
{
    /// <summary>Строки записи и чтения одного типа и сколько байт он занимает в пакете.</summary>
    internal sealed class CodecBody
    {
        public readonly List<string> WriteLines = new List<string>();
        public readonly List<string> ReadLines = new List<string>();

        public int Length;
    }
}
