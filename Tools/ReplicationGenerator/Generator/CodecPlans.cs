using System.Collections.Generic;

namespace CubePG.ReplicationGenerator
{
    /// <summary>Что сгенерировать для одного компонента с [Replicated].</summary>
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

        /// <summary>Полное имя класса компонента с <c>global::</c>.</summary>
        public string ComponentType { get; }

        /// <summary>Имя константы в <c>GameComponentsLookup</c>: имя класса без суффикса Component, как у Jenny.</summary>
        public string LookupName { get; }

        public string CodecName => LookupName + "ReplicationCodec";

        /// <summary>Компонента ещё нет в GameComponentsLookup: кодек появится после Jenny.</summary>
        public bool IsWaitingForLookup { get; set; }
    }

    /// <summary>Часть partial-структуры с приватными полями: запись и чтение изнутри неё.</summary>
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

        /// <summary>Пусто, если структура в глобальном namespace.</summary>
        public string NamespaceName { get; }

        public string Name { get; }

        /// <summary>Есть буфер фиксированного размера: его блок копируется через указатель.</summary>
        public bool HasFixedBuffers { get; set; }
    }
}
