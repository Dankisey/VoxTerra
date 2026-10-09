using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Tests.Infrastructure;
using Entitas;
using NUnit.Framework;

namespace _Project.Code.Tests.Net
{
    /// <summary>Кодеки из генератора исходников покрывают все помеченные компоненты и держат формат пакета.</summary>
    /// <remarks>
    /// Формат держится эталонными байтами, записанными прежним кодеком на отражении: пакет обязан
    /// остаться прежним. Отражение здесь — только в тесте, чтобы найти помеченные компоненты
    /// независимо от генератора.
    /// </remarks>
    [TestFixture]
    public sealed class GeneratedReplicationCodecTests
    {
        private const int FIRST_SEED = 0;
        private const int OTHER_SEED = 50;
        private const int ROUNDS = 100;

        private ReplicatedComponentCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = ReplicatedComponentCatalog.Game;
        }

        /// <remarks>
        /// Генератор, который не запустился или пропустил компонент, не ломает компиляцию — его ловит этот
        /// тест: каждый компонент с [Replicated] обязан иметь кодек, а кодек без метки — лишний.
        /// </remarks>
        [Test]
        public void EveryMarkedComponent_HasAGeneratedCodec_AndNothingElse()
        {
            Assert.That(_catalog.ComponentCount, Is.EqualTo(GameComponentsLookup.TotalComponents));

            for (int index = 0; index < GameComponentsLookup.TotalComponents; index++)
            {
                Type type = GameComponentsLookup.componentTypes[index];
                bool isMarked = type.GetCustomAttribute<ReplicatedAttribute>() != null;

                Assert.That(_catalog.IsReplicated(index), Is.EqualTo(isMarked), type.Name);

                if (isMarked)
                    Assert.That(_catalog.CodecOf(index).Type, Is.EqualTo(type), type.Name);
            }
        }

        [Test]
        public void GeneratedCodec_MatchesRecordedBytes()
        {
            List<string> mismatches = new List<string>();

            foreach (int index in _catalog.Indices)
            {
                string name = GameComponentsLookup.componentNames[index];
                string actual = HexOf(Written(_catalog.CodecOf(index), Filled(index, FIRST_SEED)));
                bool isRecorded = ReplicationRecordedBytes.ByComponent.TryGetValue(name, out string recorded);

                if (isRecorded == false || recorded != actual)
                    mismatches.Add($"{{ \"{name}\", \"{actual}\" }},");
            }

            bool hasExtraRecords = ReplicationRecordedBytes.ByComponent.Count != _catalog.Indices.Count;

            Assert.That(
                mismatches,
                Is.Empty,
                "байты расходятся с эталоном; формат пакета менять нельзя. Получено:\n" + string.Join("\n", mismatches)
            );

            Assert.That(hasExtraRecords, Is.False, "в эталоне есть компоненты, которые больше не реплицируются");
        }

        /// <remarks>
        /// Читается в компонент с другими значениями: так из пула приходит старый компонент. Непрочитанное
        /// поле осталось бы старым, и повторная запись разошлась бы с исходными байтами.
        /// </remarks>
        [Test]
        public void GeneratedCodec_ReadsBackEveryField()
        {
            foreach (int index in _catalog.Indices)
            {
                string name = GameComponentsLookup.componentNames[index];
                ReplicatedComponentCodec codec = _catalog.CodecOf(index);
                byte[] original = Written(codec, Filled(index, FIRST_SEED));
                IComponent stale = Filled(index, OTHER_SEED);

                ReplicationReader reader = new ReplicationReader(new ArraySegment<byte>(original));
                codec.Read(reader, stale);

                Assert.That(reader.IsAtEnd, Is.True, name + ": прочитано не всё");
                Assert.That(Written(codec, stale), Is.EqualTo(original), name);
            }
        }

        /// <remarks>Одно выделение на круг — сам читатель пакета; поля пишутся и читаются без упаковки.</remarks>
        [Test]
        public void GeneratedCodecs_WriteAndReadWithoutGarbage()
        {
            const int ALLOWED_ALLOCATIONS_PER_ROUND = 1;
            Dictionary<int, IComponent> components = _catalog.Indices.ToDictionary(index => index, index => Filled(index, FIRST_SEED));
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
            for (int position = 0; position < _catalog.Indices.Count; position++)
            {
                int index = _catalog.Indices[position];
                _catalog.CodecOf(index).Write(writer, components[index]);
            }
        }

        private void ReadAll(ReplicationReader reader, Dictionary<int, IComponent> components)
        {
            for (int position = 0; position < _catalog.Indices.Count; position++)
            {
                int index = _catalog.Indices[position];
                _catalog.CodecOf(index).Read(reader, components[index]);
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
