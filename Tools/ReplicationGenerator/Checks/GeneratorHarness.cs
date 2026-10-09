using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CubePG.ReplicationGenerator.Checks
{
    /// <summary>Компилирует образец кода с генератором так же, как Unity компилирует Shared.</summary>
    /// <remarks>
    /// Заглушки повторяют только форму проектных типов, которую видит генератор. Математика и
    /// «чужая» структура подключаются готовой сборкой, а не исходником: у Unity они тоже приходят
    /// метаданными, где приватные поля не видны.
    /// </remarks>
    internal sealed class GeneratorHarness
    {
        private const string STUBS = @"
namespace Entitas { public interface IComponent { } }
namespace Entitas.CodeGeneration.Attributes
{
    public class ContextAttribute : System.Attribute { }
    public sealed class UniqueAttribute : System.Attribute { }
}
public sealed class GameAttribute : Entitas.CodeGeneration.Attributes.ContextAttribute { }
namespace _Project.Code.Shared.EntitasCore { public sealed class ReplicatedAttribute : System.Attribute { } }
namespace _Project.Code.Shared.Net.Replication
{
    public sealed class ReplicationWriter
    {
        public void WriteBool(bool value) { }
        public void WriteByte(byte value) { }
        public void WriteUInt16(ushort value) { }
        public void WriteUInt32(uint value) { }
        public void WriteUInt64(ulong value) { }
        public void WriteSingle(float value) { }
        public void WriteDouble(double value) { }
        public void WriteBytes(System.IntPtr source, int count) { }
    }

    public sealed class ReplicationReader
    {
        public bool ReadBool() { return false; }
        public byte ReadByte() { return 0; }
        public ushort ReadUInt16() { return 0; }
        public uint ReadUInt32() { return 0; }
        public ulong ReadUInt64() { return 0; }
        public float ReadSingle() { return 0; }
        public double ReadDouble() { return 0; }
        public void ReadBytes(System.IntPtr destination, int count) { }
    }

    internal abstract class ReplicatedComponentCodec
    {
        protected ReplicatedComponentCodec(System.Type type, int encodedLength) { }
        public abstract void Write(ReplicationWriter writer, Entitas.IComponent component);
        public abstract void Read(ReplicationReader reader, Entitas.IComponent component);
    }
}
";

        private const string LIBRARY = @"
namespace Unity.Mathematics { public struct float3 { public float x; public float y; public float z; } }
namespace Other { public struct Foreign { public int Value; } }
";

        private static readonly MetadataReference _library = CompileLibrary();

        public GeneratorResult Run(string source, IEnumerable<string> lookupNames, string assemblyName = ReplicationCodecGenerator.SHARED_ASSEMBLY)
        {
            List<SyntaxTree> trees = new List<SyntaxTree>
            {
                CSharpSyntaxTree.ParseText(STUBS),
                CSharpSyntaxTree.ParseText(LookupOf(lookupNames)),
                CSharpSyntaxTree.ParseText(source)
            };

            CSharpCompilation compilation = CSharpCompilation.Create(
                assemblyName,
                trees,
                References().Append(_library),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true)
            );

            GeneratorDriver driver = CSharpGeneratorDriver.Create(new ReplicationCodecGenerator());
            driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation updated, out ImmutableArray<Diagnostic> generatorDiagnostics);
            GeneratorRunResult run = driver.GetRunResult().Results.Single();

            Dictionary<string, string> sources = run.GeneratedSources.ToDictionary(
                generated => generated.HintName,
                generated => generated.SourceText.ToString()
            );

            List<Diagnostic> compileErrors = updated.GetDiagnostics()
                .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
                .ToList();

            return new GeneratorResult(run.Diagnostics.Concat(generatorDiagnostics).ToList(), compileErrors, sources);
        }

        private static string LookupOf(IEnumerable<string> names)
        {
            List<string> list = names.ToList();
            IEnumerable<string> constants = list.Select((name, index) => "public const int " + name + " = " + index + ";");

            return "public static class GameComponentsLookup { "
                + string.Join(" ", constants)
                + " public const int TotalComponents = " + list.Count + "; }";
        }

        private static IEnumerable<MetadataReference> References()
        {
            string trusted = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES");

            return trusted.Split(Path.PathSeparator).Select(path => (MetadataReference)MetadataReference.CreateFromFile(path));
        }

        private static MetadataReference CompileLibrary()
        {
            CSharpCompilation library = CSharpCompilation.Create(
                "Library",
                new[] { CSharpSyntaxTree.ParseText(LIBRARY) },
                References(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
            );

            using (MemoryStream image = new MemoryStream())
            {
                Microsoft.CodeAnalysis.Emit.EmitResult result = library.Emit(image);

                if (result.Success == false)
                    throw new InvalidOperationException("Не собралась библиотека образцов: " + string.Join("; ", result.Diagnostics));

                return MetadataReference.CreateFromImage(image.ToArray());
            }
        }
    }

    internal sealed class GeneratorResult
    {
        public readonly List<Diagnostic> Diagnostics;
        public readonly List<Diagnostic> CompileErrors;
        public readonly Dictionary<string, string> Sources;

        public GeneratorResult(List<Diagnostic> diagnostics, List<Diagnostic> compileErrors, Dictionary<string, string> sources)
        {
            Diagnostics = diagnostics;
            CompileErrors = compileErrors;
            Sources = sources;
        }
    }
}
