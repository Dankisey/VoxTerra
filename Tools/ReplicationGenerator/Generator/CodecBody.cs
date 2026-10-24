using System.Collections.Generic;

namespace VoxTerra.ReplicationGenerator
{
    internal sealed class CodecBody
    {
        public readonly List<string> WriteLines = new List<string>();
        public readonly List<string> ReadLines = new List<string>();

        public int Length;
    }
}
