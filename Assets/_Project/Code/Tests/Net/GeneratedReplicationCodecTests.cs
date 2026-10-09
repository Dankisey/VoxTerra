using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Tests.Infrastructure;
using Entitas;
using NUnit.Framework;

namespace _Project.Code.Tests.Net
{
    /// <summary>Кодеки из генератора исходников пишут и читают ровно то же, что прежний кодек на отражении.</summary>
    /// <remarks>
    /// Пока каталог работает на отражении, оно — образец: побайтное совпадение значит, что переключение
    /// не изменит пакет. Эталонные байты записаны впрок: после удаления кодека на отражении сравнивать
    /// станет не с чем, а формат пакета менять нельзя.
    /// </remarks>
    [TestFixture]
    public sealed class GeneratedReplicationCodecTests
    {
        private const int FIRST_SEED = 0;
        private const int OTHER_SEED = 50;
        private const int ROUNDS = 100;

        private ReplicatedComponentCatalog _reflected;
        private ReplicatedComponentCodec[] _generated;

        [SetUp]
        public void SetUp()
        {
            _reflected = ReplicatedComponentCatalog.Game;
            _generated = GeneratedReplicationCodecs.CreateByComponentIndex();
        }

        [Test]
        public void EveryReplicatedComponent_HasAGeneratedCodec()
        {
            Assert.That(_generated.Length, Is.EqualTo(GameComponentsLookup.TotalComponents));

            for (int index = 0; index < _generated.Length; index++)
            {
                string name = GameComponentsLookup.componentNames[index];
                bool hasGenerated = _generated[index] != null;

                Assert.That(hasGenerated, Is.EqualTo(_reflected.IsReplicated(index)), name);

                if (hasGenerated)
                    Assert.That(_generated[index].Type, Is.EqualTo(GameComponentsLookup.componentTypes[index]), name);
            }
        }

        [Test]
        public void GeneratedCodec_WritesTheSameBytesAsReflection()
        {
            foreach (int index in _reflected.Indices)
            {
                string name = GameComponentsLookup.componentNames[index];
                IComponent component = Filled(index, FIRST_SEED);
                byte[] reflected = Written(_reflected.CodecOf(index), component);
                byte[] generated = Written(_generated[index], component);

                Assert.That(generated, Is.EqualTo(reflected), name);
                Assert.That(_generated[index].EncodedLength, Is.EqualTo(_reflected.CodecOf(index).EncodedLength), name);
            }
        }

        /// <remarks>Читается в компонент с другими значениями: так из пула приходит старый компонент, и ни одно поле не должно в нём остаться.</remarks>
        [Test]
        public void GeneratedCodec_ReadsBackEveryField()
        {
            foreach (int index in _reflected.Indices)
            {
                string name = GameComponentsLookup.componentNames[index];
                ReplicatedComponentCodec codec = _generated[index];
                byte[] original = Written(codec, Filled(index, FIRST_SEED));
                IComponent stale = Filled(index, OTHER_SEED);

                ReplicationReader reader = new ReplicationReader(new ArraySegment<byte>(original));
                codec.Read(reader, stale);

                Assert.That(reader.IsAtEnd, Is.True, name + ": прочитано не всё");
                Assert.That(Written(_reflected.CodecOf(index), stale), Is.EqualTo(original), name);
            }
        }

        [Test]
        public void GeneratedCodec_MatchesRecordedBytes()
        {
            List<string> mismatches = new List<string>();

            foreach (int index in _reflected.Indices)
            {
                string name = GameComponentsLookup.componentNames[index];
                string actual = HexOf(Written(_generated[index], Filled(index, FIRST_SEED)));
                bool isRecorded = ReplicationRecordedBytes.ByComponent.TryGetValue(name, out string recorded);

                if (isRecorded == false || recorded != actual)
                    mismatches.Add($"{{ \"{name}\", \"{actual}\" }},");
            }

            bool hasExtraRecords = ReplicationRecordedBytes.ByComponent.Count != _reflected.Indices.Count;

            Assert.That(
                mismatches,
                Is.Empty,
                "байты расходятся с эталоном; формат пакета менять нельзя. Получено:\n" + string.Join("\n", mismatches)
            );

            Assert.That(hasExtraRecords, Is.False, "в эталоне есть компоненты, которые больше не реплицируются");
        }

        /// <remarks>Одно выделение на круг — сам читатель пакета; поля пишутся и читаются без упаковки.</remarks>
        [Test]
        public void GeneratedCodecs_WriteAndReadWithoutGarbage()
        {
            const int ALLOWED_ALLOCATIONS_PER_ROUND = 1;
            Dictionary<int, IComponent> components = _reflected.Indices.ToDictionary(index => index, index => Filled(index, FIRST_SEED));
            ReplicationWriter writer = new ReplicationWriter();
            WriteAll(writer, components);
            byte[] packet = writer.Written.ToArray();

            int allocations = AllocationCounter.Count(
                () =>
                {
                    writer.Clear();
                    WriteAll(writer, components);
                    ReadAll(new ReplicationReader(new ArraySegment<byte>(packet)), components);
                },
                ROUNDS
            );

            Assert.That(allocations, Is.LessThanOrEqualTo(ALLOWED_ALLOCATIONS_PER_ROUND * ROUNDS));
        }

        private void WriteAll(ReplicationWriter writer, Dictionary<int, IComponent> components)
        {
            for (int position = 0; position < _reflected.Indices.Count; position++)
            {
                int index = _reflected.Indices[position];
                _generated[index].Write(writer, components[index]);
            }
        }

        private void ReadAll(ReplicationReader reader, Dictionary<int, IComponent> components)
        {
            for (int position = 0; position < _reflected.Indices.Count; position++)
            {
                int index = _reflected.Indices[position];
                _generated[index].Read(reader, components[index]);
            }
        }

        private static IComponent Filled(int index, int seed)
        {
            Type type = GameComponentsLookup.componentTypes[index];

            return (IComponent)new DistinctFieldValues(seed).Create(type);
        }

        private static byte[] Written(ReplicatedComponentCodec codec, IComponent component)
        {
            ReplicationWriter writer = new ReplicationWriter();
            codec.Write(writer, component);

            return writer.Written.ToArray();
        }

        private static string HexOf(byte[] bytes)
        {
            StringBuilder hex = new StringBuilder(bytes.Length * 2);

            foreach (byte value in bytes)
                hex.Append(value.ToString("x2"));

            return hex.ToString();
        }
    }
}
