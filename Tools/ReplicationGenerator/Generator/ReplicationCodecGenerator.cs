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

        private readonly CodecSourceWriter _writer = new CodecSourceWriter();
        private readonly ReplicationDiagnostics _diagnostics = new ReplicationDiagnostics();
        private readonly PrimitiveCodecFinder _primitives = new PrimitiveCodecFinder();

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

            context.RegisterSourceOutput(plans.Collect().Combine(isShared), (output, source) => Emit(output, source.Left, source.Right));
        }

        private ComponentCodecPlan PlanOf(GeneratorAttributeSyntaxContext attributeContext)
        {
            INamedTypeSymbol component = (INamedTypeSymbol)attributeContext.TargetSymbol;
            Compilation compilation = attributeContext.SemanticModel.Compilation;

            return new ComponentCodecPlanner(compilation, component, _diagnostics, _primitives).Plan();
        }

        // Partial output would hide the original error under dependent compilation errors.
        private void Emit(SourceProductionContext output, ImmutableArray<ComponentCodecPlan> plans, bool isShared)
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

            output.AddSource(CodecSourceWriter.REGISTRY_NAME + ".g.cs", _writer.Registry(ordered));
        }
    }
}
