using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace CubePG.ReplicationGenerator.Checks
{
    /// <summary>Проверки генератора: правильный набор компилируется, каждый запрет даёт свою ошибку.</summary>
    /// <remarks>
    /// Код выхода не ноль — хотя бы одна проверка провалена; build.ps1 тогда не копирует DLL в Unity.
    /// С ключом --print печатает код, созданный для правильного набора.
    /// </remarks>
    internal static class Program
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

        // 46 байт чисел + Inner (1 + 12 + 1) + Buffer (8 + 16 + 1 + Inner 14).
        private const int EVERYTHING_LENGTH = 99;
        private const int BUFFER_LENGTH = 39;

        private static readonly string[] _validNames = { "Everything", "SecondBuffer", "Flag" };

        private static int _failures;

        private static int Main(string[] arguments)
        {
            GeneratorHarness harness = new GeneratorHarness();

            if (arguments.Contains(PRINT_KEY))
                Print(harness.Run(VALID, _validNames));

            CheckValidSet(harness);
            CheckOtherAssembly(harness);
            CheckWaitingForJenny(harness);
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

            Console.WriteLine(_failures == 0 ? "Все проверки генератора пройдены." : "Провалено проверок: " + _failures);

            return _failures == 0 ? 0 : 1;
        }

        private static void CheckValidSet(GeneratorHarness harness)
        {
            const string NAME = "правильный набор";
            GeneratorResult result = harness.Run(VALID, _validNames);

            Expect(result.Diagnostics.Count == 0, NAME, "ошибки генератора: " + Describe(result.Diagnostics));
            Expect(result.CompileErrors.Count == 0, NAME, "созданный код не компилируется: " + Describe(result.CompileErrors));

            string[] expectedFiles =
            {
                "EverythingReplicationCodec.g.cs",
                "SecondBufferReplicationCodec.g.cs",
                "FlagReplicationCodec.g.cs",
                "Game.Sample.Buffer.Replication.g.cs",
                "GeneratedReplicationCodecs.g.cs"
            };

            foreach (string file in expectedFiles)
                Expect(result.Sources.ContainsKey(file), NAME, "нет файла " + file);

            Expect(result.Sources.Count == expectedFiles.Length, NAME, "лишние файлы: " + string.Join(", ", result.Sources.Keys));
            Expect(Contains(result, "EverythingReplicationCodec.g.cs", "), " + EVERYTHING_LENGTH + ")"), NAME, "длина Everything не " + EVERYTHING_LENGTH);
            Expect(Contains(result, "SecondBufferReplicationCodec.g.cs", "), " + BUFFER_LENGTH + ")"), NAME, "длина буфера не " + BUFFER_LENGTH);
            Expect(Contains(result, "FlagReplicationCodec.g.cs", "), 0)"), NAME, "у флага есть длина");
        }

        private static void CheckOtherAssembly(GeneratorHarness harness)
        {
            const string NAME = "другая сборка";
            string broken = VALID.Replace("public bool Bool;", "public string Text;");
            GeneratorResult result = harness.Run(broken, _validNames, "_Project.Client");

            Expect(result.Sources.Count == 0, NAME, "создан код вне Shared");
            Expect(result.Diagnostics.Count == 0, NAME, "ошибки вне Shared: " + Describe(result.Diagnostics));
        }

        /// <remarks>Новый компонент ещё не прошёл через Jenny: сборка обязана пройти, иначе Jenny нечего читать.</remarks>
        private static void CheckWaitingForJenny(GeneratorHarness harness)
        {
            const string NAME = "компонента нет в GameComponentsLookup";
            string[] namesWithoutFlag = { "Everything", "SecondBuffer" };
            GeneratorResult result = harness.Run(VALID, namesWithoutFlag);
            List<string> ids = result.Diagnostics.Select(diagnostic => diagnostic.Id).ToList();

            Expect(ids.Count == 1 && ids[0] == "CPGR010", NAME, "получено: " + Describe(result.Diagnostics));
            Expect(result.Diagnostics.All(diagnostic => diagnostic.Severity == DiagnosticSeverity.Warning), NAME, "это должно быть предупреждение");
            Expect(result.CompileErrors.Count == 0, NAME, "сборка не прошла: " + Describe(result.CompileErrors));
            Expect(result.Sources.ContainsKey("FlagReplicationCodec.g.cs") == false, NAME, "создан кодек без номера");
            Expect(Contains(result, "GeneratedReplicationCodecs.g.cs", "EverythingReplicationCodec"), NAME, "реестр потерял остальные кодеки");
        }

        private static void CheckRefusal(GeneratorHarness harness, string expectedId, string field, string extraTypes = "", string attributes = "[Game, Replicated]")
        {
            string name = expectedId + " (" + field + ")";
            string source = USINGS
                + "namespace Game.Sample\n{\n"
                + extraTypes + "\n"
                + attributes + "\npublic sealed class BrokenComponent : IComponent\n{\n" + field + "\n}\n}\n";

            GeneratorResult result = harness.Run(source, new[] { "Broken" });
            List<string> ids = result.Diagnostics.Select(diagnostic => diagnostic.Id).Distinct().ToList();

            Expect(ids.Count == 1 && ids[0] == expectedId, name, "получено: " + Describe(result.Diagnostics));
            Expect(result.Sources.Count == 0, name, "при ошибке создан код");
        }

        private static void Print(GeneratorResult result)
        {
            foreach (KeyValuePair<string, string> source in result.Sources)
                Console.WriteLine("// ===== " + source.Key + "\n" + source.Value);
        }

        private static bool Contains(GeneratorResult result, string file, string text)
        {
            return result.Sources.TryGetValue(file, out string source) && source.Contains(text);
        }

        private static string Describe(IEnumerable<Diagnostic> diagnostics)
        {
            List<Diagnostic> list = diagnostics.ToList();

            return list.Count == 0 ? "ничего" : string.Join("; ", list.Select(diagnostic => diagnostic.Id + " " + diagnostic.GetMessage()));
        }

        private static void Expect(bool condition, string check, string failure)
        {
            if (condition)
                return;

            _failures++;
            Console.WriteLine("ПРОВАЛ [" + check + "]: " + failure);
        }
    }
}
