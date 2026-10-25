using System.Collections.Generic;
using System.Text;

namespace VoxTerra.ReplicationGenerator
{
    // FNV-1a over the wire layout text: component indexes, codec lengths, and field write order.
    internal sealed class SchemaFingerprint
    {
        private const ulong OFFSET_BASIS = 14695981039346656037UL;
        private const ulong PRIME = 1099511628211UL;

        public ulong Compute(string lookupLayout, IReadOnlyList<ComponentCodecPlan> plans)
        {
            StringBuilder layout = new StringBuilder(lookupLayout);
            HashSet<string> writtenStructs = new HashSet<string>();

            foreach (ComponentCodecPlan plan in plans)
            {
                AppendBody(layout, plan.LookupName, plan.Body);

                foreach (StructCodecPlan structPlan in plan.Structs)
                {
                    if (writtenStructs.Add(structPlan.FullName))
                        AppendBody(layout, structPlan.FullName, structPlan.Body);
                }
            }

            return HashOf(layout.ToString());
        }

        private void AppendBody(StringBuilder layout, string name, CodecBody body)
        {
            layout.Append('\n').Append(name).Append(':').Append(body.Length);

            foreach (string line in body.WriteLines)
                layout.Append('\n').Append(line);
        }

        private ulong HashOf(string text)
        {
            ulong hash = OFFSET_BASIS;

            foreach (byte value in Encoding.UTF8.GetBytes(text))
            {
                hash ^= value;
                hash *= PRIME;
            }

            return hash;
        }
    }
}
