using Microsoft.CodeAnalysis;

namespace CubePG.ReplicationGenerator
{
    /// <summary>Отказ, найденный при разборе компонента; сообщается после сбора всех компонентов.</summary>
    internal sealed class DiagnosticInfo
    {
        public readonly DiagnosticDescriptor Descriptor;
        public readonly Location Location;
        public readonly object[] Arguments;

        public DiagnosticInfo(DiagnosticDescriptor descriptor, Location location, params object[] arguments)
        {
            Descriptor = descriptor;
            Location = location;
            Arguments = arguments;
        }

        public Diagnostic ToDiagnostic()
        {
            return Diagnostic.Create(Descriptor, Location, Arguments);
        }
    }
}
