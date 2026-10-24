using Microsoft.CodeAnalysis;

namespace VoxTerra.ReplicationGenerator
{
    internal static class ReplicationDiagnostics
    {
        private const string CATEGORY = "VoxTerra.Replication";

        public static readonly DiagnosticDescriptor UnsupportedType = Error(
            "CPGR001",
            "Unsupported replicated field type",
            "Field {0} of type {1} cannot be replicated: use numbers, bool, enums, or structs of these. Remove [Replicated] from the component or change the field type."
        );

        public static readonly DiagnosticDescriptor StructNotPartial = Error(
            "CPGR002",
            "Struct must be partial",
            "Struct {1} (field {0}) has private fields or a fixed-size buffer: declare it partial so the generator can add read and write methods inside it."
        );

        public static readonly DiagnosticDescriptor UniqueComponent = Error(
            "CPGR003",
            "Unique components cannot be replicated",
            "Component {0} has both [Unique] and [Replicated]: only entity components can be replicated."
        );

        public static readonly DiagnosticDescriptor ReadOnlyField = Error(
            "CPGR004",
            "Readonly field",
            "Field {0} is readonly: the generator cannot read a packet value into it."
        );

        public static readonly DiagnosticDescriptor AutoProperty = Error(
            "CPGR005",
            "Auto-property instead of a field",
            "{0} is an auto-property: replace it with a field; only fields can be replicated."
        );

        public static readonly DiagnosticDescriptor NotGameComponent = Error(
            "CPGR006",
            "Component is not in the Game context",
            "Component {0} has [Replicated] without [Game]: packet indices come from GameComponentsLookup."
        );

        public static readonly DiagnosticDescriptor HiddenComponentField = Error(
            "CPGR007",
            "Component field is not public",
            "Field {0} is not public: the generator reads and writes component fields from outside."
        );

        public static readonly DiagnosticDescriptor ForeignStruct = Error(
            "CPGR008",
            "Struct from another assembly",
            "Field {0} of type {1}: only public fields of structs from another assembly are visible, so layout cannot be verified. Use Unity.Mathematics types or project structs."
        );

        public static readonly DiagnosticDescriptor NestedStruct = Error(
            "CPGR009",
            "Nested partial struct",
            "Struct {1} (field {0}) is nested in another type: move it to namespace scope so the generator can add its partial declaration."
        );

        public static readonly DiagnosticDescriptor NotInLookupYet = new DiagnosticDescriptor(
            "CPGR010",
            "Component not yet in GameComponentsLookup",
            "Component {0} is not yet in GameComponentsLookup: its codec will be generated after Jenny-Gen.bat gen and recompilation.",
            CATEGORY,
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true
        );

        private static DiagnosticDescriptor Error(string id, string title, string message)
        {
            return new DiagnosticDescriptor(id, title, message, CATEGORY, DiagnosticSeverity.Error, isEnabledByDefault: true);
        }
    }
}
