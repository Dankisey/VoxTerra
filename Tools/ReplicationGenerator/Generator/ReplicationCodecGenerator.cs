using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace VoxTerra.ReplicationGenerator
{
    [Generator]
    public sealed class ReplicationCodecGenerator : IIncrementalGenerator
    {
        public const string SHARED_ASSEMBLY = "_Project.Shared";
        public const string REPLICATED_ATTRIBUTE = "_Project.Code.Shared.EntitasCore.ReplicatedAttribute";
        public const string LOOKUP_TYPE = "GameComponentsLookup";

        private readonly CodecSourceWriter _writer = new CodecSourceWriter();
        private readonly ReplicationDiagnostics _diagnostics = new ReplicationDiagnostics();
        private readonly PrimitiveCodecFinder _primitives = new PrimitiveCodecFinder();
        private readonly SchemaFingerprint _fingerprint = new SchemaFingerprint();

        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValuesProvider<ComponentCodecPlan> plans = context.SyntaxProvider.ForAttributeWithMetadataName(
                REPLICATED_ATTRIBUTE,
                (node, cancellation) => node is ClassDeclarationSyntax,
                (attributeContext, cancellation) => PlanOf(attributeContext)
            );

            IncrementalValueProvider<bool> isShared = context.CompilationProvider.Select(
                (compilation, cancellation) => compilation.AssemblyName == SHARED_ASSEMBLY
            );

            IncrementalValueProvider<string> lookupLayout = context.CompilationProvider.Select(
                (compilation, cancellation) => LookupLayoutOf(compilation)
            );

            context.RegisterSourceOutput(
                plans.Collect().Combine(isShared).Combine(lookupLayout),
                (output, source) => Emit(output, source.Left.Left, source.Left.Right, source.Right)
            );
        }

        private ComponentCodecPlan PlanOf(GeneratorAttributeSyntaxContext attributeContext)
        {
            INamedTypeSymbol component = (INamedTypeSymbol)attributeContext.TargetSymbol;
            Compilation compilation = attributeContext.SemanticModel.Compilation;

            return new ComponentCodecPlanner(compilation, component, _diagnostics, _primitives).Plan();
        }

        // Indexes travel in every packet, so adding any component, replicated or not, changes the layout.
        private string LookupLayoutOf(Compilation compilation)
        {
            INamedTypeSymbol lookup = compilation.GetTypeByMetadataName(LOOKUP_TYPE);

            if (lookup == null)
                return string.Empty;

            IEnumerable<string> entries = lookup.GetMembers()
                .OfType<IFieldSymbol>()
                .Where(field => field.IsConst && field.ConstantValue is int)
                .OrderBy(field => (int)field.ConstantValue)
                .ThenBy(field => field.Name, System.StringComparer.Ordinal)
                .Select(field => field.Name + "=" + field.ConstantValue);

            return string.Join(";", entries);
        }

        // Partial output would hide the original error under dependent compilation errors.
        private void Emit(SourceProductionContext output, ImmutableArray<ComponentCodecPlan> plans, bool isShared, string lookupLayout)
        {
            if (isShared == false)
                return;

            List<DiagnosticInfo> diagnostics = plans.SelectMany(plan => plan.Diagnostics).ToList();

            foreach (DiagnosticInfo diagnostic in diagnostics)
                output.ReportDiagnostic(diagnostic.ToDiagnostic());

            bool hasErrors = diagnostics.Any(diagnostic => diagnostic.Descriptor.DefaultSeverity == DiagnosticSeverity.Error);

            if (hasErrors)
                return;

            List<ComponentCodecPlan> ordered = plans
                .Where(plan => plan.IsWaitingForLookup == false)
                .OrderBy(plan => plan.LookupName, System.StringComparer.Ordinal)
                .ToList();

            HashSet<string> writtenStructs = new HashSet<string>();

            foreach (ComponentCodecPlan plan in ordered)
            {
                output.AddSource(plan.CodecName + ".g.cs", _writer.ComponentCodec(plan));

                foreach (StructCodecPlan structPlan in plan.Structs)
                {
                    if (writtenStructs.Add(structPlan.FullName))
                        output.AddSource(structPlan.FullName + ".Replication.g.cs", _writer.StructPart(structPlan));
                }
            }

            ulong fingerprint = _fingerprint.Compute(lookupLayout, ordered);
            output.AddSource(CodecSourceWriter.REGISTRY_NAME + ".g.cs", _writer.Registry(ordered, fingerprint));
        }
    }
}
