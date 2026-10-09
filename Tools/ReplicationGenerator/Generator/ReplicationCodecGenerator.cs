using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CubePG.ReplicationGenerator
{
    /// <summary>Генерирует для каждого компонента с [Replicated] кодек с прямыми вызовами записи и чтения.</summary>
    /// <remarks>
    /// Unity подключает анализатор к сборке, рядом с которой лежит DLL, и ко всем сборкам, которые
    /// на неё ссылаются. Компоненты объявлены только в Shared, поэтому в остальных сборках генератор
    /// ничего не создаёт: иначе Client и Server получили бы свои копии тех же классов.
    /// </remarks>
    [Generator]
    public sealed class ReplicationCodecGenerator : IIncrementalGenerator
    {
        public const string SHARED_ASSEMBLY = "_Project.Shared";
        public const string REPLICATED_ATTRIBUTE = "_Project.Code.Shared.EntitasCore.ReplicatedAttribute";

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

        private static ComponentCodecPlan PlanOf(GeneratorAttributeSyntaxContext attributeContext)
        {
            INamedTypeSymbol component = (INamedTypeSymbol)attributeContext.TargetSymbol;
            Compilation compilation = attributeContext.SemanticModel.Compilation;

            return new ComponentCodecPlanner(compilation, component).Plan();
        }

        /// <remarks>
        /// При любой ошибке не создаётся ничего: ошибка и так валит сборку, а частичный набор кодеков
        /// дал бы лишь пачку производных ошибок поверх настоящей. Компонент, которого ещё нет в
        /// GameComponentsLookup, пропускается с предупреждением: его кодек появится после Jenny.
        /// </remarks>
        private static void Emit(SourceProductionContext output, ImmutableArray<ComponentCodecPlan> plans, bool isShared)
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
                output.AddSource(plan.CodecName + ".g.cs", CodecSourceWriter.ComponentCodec(plan));

                foreach (StructCodecPlan structPlan in plan.Structs)
                {
                    if (writtenStructs.Add(structPlan.FullName))
                        output.AddSource(structPlan.FullName + ".Replication.g.cs", CodecSourceWriter.StructPart(structPlan));
                }
            }

            output.AddSource(CodecSourceWriter.REGISTRY_NAME + ".g.cs", CodecSourceWriter.Registry(ordered));
        }
    }
}
