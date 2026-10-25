using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace VoxTerra.ReplicationGenerator.Checks
{
    internal sealed class Program
    {
        private const string PRINT_KEY = "--print";
        private const string USINGS ="using Entitas; using Entitas.CodeGeneration.Attributes; using _Project.Code.Shared.EntitasCore;\n";

        private const string VALID = USINGS + @"
namespace Game.Sample
{
    public enum Mode : byte { First, Second }
    public enum Signed : sbyte { Low = -1, High = 1 }

    public struct Inner
    {
        public Mode Mode;
        public Unity.Mathematics.float3 Point;
        public bool IsOn;
    }

    public unsafe partial struct Buffer
    {
        private const int CAPACITY = 4;
        private static int _created;

        private fixed ushort _ids[CAPACITY];
        private fixed float _values[CAPACITY];
        private byte _count;
        public Inner Nested;

        public int Count => _count;
    }

    [Game, Replicated]
    public sealed class EverythingComponent : IComponent
    {
        public bool Bool;
        public byte Byte;
        public sbyte SByte;
        public short Short;
        public ushort UShort;
        public char Char;
        public int Int;
        public uint UInt;
        public long Long;
        public ulong ULong;
        public float Float;
        public double Double;
        public Signed Signed;
        public Inner Inner;
        public Buffer Buffer;
    }

    [Game, Replicated]
    public sealed class SecondBufferComponent : IComponent
    {
        public Buffer Value;
    }

    [Game, Replicated]
    public sealed class FlagComponent : IComponent
    {
    }
}
";

        private const int EVERYTHING_LENGTH = 99;
        private const int BUFFER_LENGTH = 39;

        private readonly string[] _validNames = { "Everything", "SecondBuffer", "Flag" };

        private int _failures;

        private static int Main(string[] arguments)
        {
            return new Program().Run(arguments);
        }

        private int Run(string[] arguments)
        {
            GeneratorHarness harness = new GeneratorHarness();

            if (arguments.Contains(PRINT_KEY))
                Print(harness.Run(VALID, _validNames));

            CheckValidSet(harness);
            CheckOtherAssembly(harness);
            CheckWaitingForJenny(harness);
            CheckFingerprint(harness);
            CheckRefusal(harness, "CPGR001", "public string Name;");
            CheckRefusal(harness, "CPGR001", "public Flags Value;", "public unsafe partial struct Flags { private fixed bool _items[2]; }");
            CheckRefusal(harness, "CPGR002", "public Closed Value;", "public struct Closed { private int _hidden; }");
            CheckRefusal(harness, "CPGR003", "public int Value;", attributes: "[Game, Unique, Replicated]");
            CheckRefusal(harness, "CPGR004", "public readonly int Value;");
            CheckRefusal(harness, "CPGR005", "public int Value { get; set; }");
            CheckRefusal(harness, "CPGR006", "public int Value;", attributes: "[Replicated]");
            CheckRefusal(harness, "CPGR007", "private int _value;");
            CheckRefusal(harness, "CPGR008", "public Other.Foreign Value;");
            CheckRefusal(harness, "CPGR009", "public Holder.Nested Value;", "public static class Holder { public partial struct Nested { private int _hidden; } }");

            Console.WriteLine(_failures == 0 ? "All generator checks passed." : "Failed checks: " + _failures);

            return _failures == 0 ? 0 : 1;
        }

        private void CheckValidSet(GeneratorHarness harness)
        {
            const string NAME = "valid set";
            GeneratorResult result = harness.Run(VALID, _validNames);

            Expect(result.Diagnostics.Count == 0, NAME, "generator errors: " + Describe(result.Diagnostics));
            Expect(result.CompileErrors.Count == 0, NAME, "generated code does not compile: " + Describe(result.CompileErrors));

            string[] expectedFiles =
            {
                "EverythingReplicationCodec.g.cs",
                "SecondBufferReplicationCodec.g.cs",
                "FlagReplicationCodec.g.cs",
                "Game.Sample.Buffer.Replication.g.cs",
                "GeneratedReplicationCodecs.g.cs"
            };

            foreach (string file in expectedFiles)
                Expect(result.Sources.ContainsKey(file), NAME, "missing file " + file);

            Expect(result.Sources.Count == expectedFiles.Length, NAME, "unexpected files: " + string.Join(", ", result.Sources.Keys));
            Expect(Contains(result, "EverythingReplicationCodec.g.cs", "), " + EVERYTHING_LENGTH + ")"), NAME, "Everything length is not " + EVERYTHING_LENGTH);
            Expect(Contains(result, "SecondBufferReplicationCodec.g.cs", "), " + BUFFER_LENGTH + ")"), NAME, "buffer length is not " + BUFFER_LENGTH);
            Expect(Contains(result, "FlagReplicationCodec.g.cs", "), 0)"), NAME, "the flag has a nonzero length");
        }

        private void CheckOtherAssembly(GeneratorHarness harness)
        {
            const string NAME = "other assembly";
            string broken = VALID.Replace("public bool Bool;", "public string Text;");
            GeneratorResult result = harness.Run(broken, _validNames, "_Project.Client");

            Expect(result.Sources.Count == 0, NAME, "generated code outside Shared");
            Expect(result.Diagnostics.Count == 0, NAME, "errors outside Shared: " + Describe(result.Diagnostics));
        }

        private void CheckWaitingForJenny(GeneratorHarness harness)
        {
            const string NAME = "component missing from GameComponentsLookup";
            string[] namesWithoutFlag = { "Everything", "SecondBuffer" };
            GeneratorResult result = harness.Run(VALID, namesWithoutFlag);
            List<string> ids = result.Diagnostics.Select(diagnostic => diagnostic.Id).ToList();

            Expect(ids.Count == 1 && ids[0] == "CPGR010", NAME, "received: " + Describe(result.Diagnostics));
            Expect(result.Diagnostics.All(diagnostic => diagnostic.Severity == DiagnosticSeverity.Warning), NAME, "expected a warning");
            Expect(result.CompileErrors.Count == 0, NAME, "compilation failed: " + Describe(result.CompileErrors));
            Expect(result.Sources.ContainsKey("FlagReplicationCodec.g.cs") == false, NAME, "generated a codec without an index");
            Expect(Contains(result, "GeneratedReplicationCodecs.g.cs", "EverythingReplicationCodec"), NAME, "the registry lost the other codecs");
        }

        private void CheckFingerprint(GeneratorHarness harness)
        {
            const string NAME = "schema fingerprint";
            string original = FingerprintOf(harness.Run(VALID, _validNames));
            string repeated = FingerprintOf(harness.Run(VALID, _validNames));
            string changedField = FingerprintOf(harness.Run(VALID.Replace("public int Int;", "public uint Int;"), _validNames));
            string reorderedFields = FingerprintOf(harness.Run(VALID.Replace("public bool Bool;", string.Empty).Replace("public byte Byte;", "public byte Byte; public bool Bool;"), _validNames));
            string[] shiftedNames = { "Plain", "Everything", "SecondBuffer", "Flag" };
            string shiftedIndexes = FingerprintOf(harness.Run(VALID, shiftedNames));

            Expect(original.Length > 0, NAME, "the registry has no fingerprint");
            Expect(original == repeated, NAME, "the same code gave different fingerprints");
            Expect(original != changedField, NAME, "a field type change kept the fingerprint");
            Expect(original != reorderedFields, NAME, "a field order change kept the fingerprint");
            Expect(original != shiftedIndexes, NAME, "a component index shift kept the fingerprint");
        }

        private string FingerprintOf(GeneratorResult result)
        {
            const string MARKER = "SCHEMA_FINGERPRINT = ";

            if (result.Sources.TryGetValue("GeneratedReplicationCodecs.g.cs", out string source) == false)
                return string.Empty;

            int start = source.IndexOf(MARKER, StringComparison.Ordinal);

            if (start < 0)
                return string.Empty;

            start += MARKER.Length;
            int end = source.IndexOf("UL;", start, StringComparison.Ordinal);

            return source.Substring(start, end - start);
        }

        private void CheckRefusal(GeneratorHarness harness, string expectedId, string field, string extraTypes = "", string attributes = "[Game, Replicated]")
        {
            string name = expectedId + " (" + field + ")";
            string source = USINGS
                + "namespace Game.Sample\n{\n"
                + extraTypes + "\n"
                + attributes + "\npublic sealed class BrokenComponent : IComponent\n{\n" + field + "\n}\n}\n";

            GeneratorResult result = harness.Run(source, new[] { "Broken" });
            List<string> ids = result.Diagnostics.Select(diagnostic => diagnostic.Id).Distinct().ToList();

            Expect(ids.Count == 1 && ids[0] == expectedId, name, "received: " + Describe(result.Diagnostics));
            Expect(result.Sources.Count == 0, name, "generated code despite an error");
        }

        private void Print(GeneratorResult result)
        {
            foreach (KeyValuePair<string, string> source in result.Sources)
                Console.WriteLine("// ===== " + source.Key + "\n" + source.Value);
        }

        private bool Contains(GeneratorResult result, string file, string text)
        {
            return result.Sources.TryGetValue(file, out string source) && source.Contains(text);
        }

        private string Describe(IEnumerable<Diagnostic> diagnostics)
        {
            List<Diagnostic> list = diagnostics.ToList();

            return list.Count == 0 ? "none" : string.Join("; ", list.Select(diagnostic => diagnostic.Id + " " + diagnostic.GetMessage()));
        }

        private void Expect(bool condition, string check, string failure)
        {
            if (condition)
                return;

            _failures++;
            Console.WriteLine("FAILED [" + check + "]: " + failure);
        }
    }
}
