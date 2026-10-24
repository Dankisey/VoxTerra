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
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class GeneratedReplicationCodecTests
    {
        private const int FIRST_SEED = 0;
        private const int OTHER_SEED = 50;
        private const int ROUNDS = 100;

        private ReplicatedComponentCatalog _catalog;
        private readonly AllocationCounter _allocationCounter;
        private readonly ReplicationRecordedBytes _replicationRecordedBytes;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public GeneratedReplicationCodecTests()
        {
            _allocationCounter = _testComposition.Get<AllocationCounter>();
            _replicationRecordedBytes = _testComposition.Get<ReplicationRecordedBytes>();
        }

        [SetUp]
        public void SetUp()
        {
            _catalog = _testComposition.Get<ReplicatedComponentCatalog>();
        }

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

            foreach (int index in _catalog.SortedIndexes)
            {
                string name = GameComponentsLookup.componentNames[index];
                string actual = HexOf(Written(_catalog.CodecOf(index), Filled(index, FIRST_SEED)));
                bool isRecorded = _replicationRecordedBytes.ByComponent.TryGetValue(name, out string recorded);

                if (isRecorded == false || recorded != actual)
                    mismatches.Add($"{{ \"{name}\", \"{actual}\" }},");
            }

            bool hasExtraRecords = _replicationRecordedBytes.ByComponent.Count != _catalog.SortedIndexes.Count;

            Assert.That(
                mismatches,
                Is.Empty,
                "Bytes differ from the baseline; packet format must stay unchanged. Received:\n" + string.Join("\n", mismatches)
            );

            Assert.That(hasExtraRecords, Is.False, "Baseline contains components no longer replicated");
        }

        [Test]
        public void GeneratedCodec_ReadsBackEveryField()
        {
            foreach (int index in _catalog.SortedIndexes)
            {
                string name = GameComponentsLookup.componentNames[index];
                ReplicatedComponentCodec codec = _catalog.CodecOf(index);
                byte[] original = Written(codec, Filled(index, FIRST_SEED));
                IComponent stale = Filled(index, OTHER_SEED);

                ReplicationReader reader = new ReplicationReader(new ArraySegment<byte>(original));
                codec.Read(reader, stale);

                Assert.That(reader.IsAtEnd, Is.True, name + ": unread data remains");
                Assert.That(Written(codec, stale), Is.EqualTo(original), name);
            }
        }

        [Test]
        public void GeneratedCodecs_WriteAndReadWithoutGarbage()
        {
            const int ALLOWED_ALLOCATIONS_PER_ROUND = 1;
            Dictionary<int, IComponent> components = _catalog.SortedIndexes.ToDictionary(index => index, index => Filled(index, FIRST_SEED));
            ReplicationWriter writer = new ReplicationWriter();
            WriteAll(writer, components);
            byte[] packet = writer.WrittenBytes.ToArray();

            int allocations = _allocationCounter.Count(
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
            for (int position = 0; position < _catalog.SortedIndexes.Count; position++)
            {
                int index = _catalog.SortedIndexes[position];
                _catalog.CodecOf(index).Write(writer, components[index]);
            }
        }

        private void ReadAll(ReplicationReader reader, Dictionary<int, IComponent> components)
        {
            for (int position = 0; position < _catalog.SortedIndexes.Count; position++)
            {
                int index = _catalog.SortedIndexes[position];
                _catalog.CodecOf(index).Read(reader, components[index]);
            }
        }

        private IComponent Filled(int index, int seed)
        {
            Type type = GameComponentsLookup.componentTypes[index];

            return (IComponent)new DistinctFieldValues(seed).Create(type);
        }

        private byte[] Written(ReplicatedComponentCodec codec, IComponent component)
        {
            ReplicationWriter writer = new ReplicationWriter();
            codec.Write(writer, component);

            return writer.WrittenBytes.ToArray();
        }

        private string HexOf(byte[] bytes)
        {
            StringBuilder hex = new StringBuilder(bytes.Length * 2);

            foreach (byte value in bytes)
                hex.Append(value.ToString("x2"));

            return hex.ToString();
        }
    }
}
