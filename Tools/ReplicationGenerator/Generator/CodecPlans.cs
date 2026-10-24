using System.Collections.Generic;

namespace VoxTerra.ReplicationGenerator
{
    internal sealed class ComponentCodecPlan
    {
        public readonly List<StructCodecPlan> Structs = new List<StructCodecPlan>();
        public readonly List<DiagnosticInfo> Diagnostics = new List<DiagnosticInfo>();
        public readonly CodecBody Body = new CodecBody();

        public ComponentCodecPlan(string componentType, string lookupName)
        {
            ComponentType = componentType;
            LookupName = lookupName;
        }

        public string ComponentType { get; }

        public string LookupName { get; }

        public string CodecName => LookupName + "ReplicationCodec";

        public bool IsWaitingForLookup { get; set; }
    }

    internal sealed class StructCodecPlan
    {
        public readonly CodecBody Body = new CodecBody();

        public StructCodecPlan(string fullName, string namespaceName, string name)
        {
            FullName = fullName;
            NamespaceName = namespaceName;
            Name = name;
        }

        public string FullName { get; }

        public string NamespaceName { get; }

        public string Name { get; }

        public bool HasFixedBuffers { get; set; }
    }
}
