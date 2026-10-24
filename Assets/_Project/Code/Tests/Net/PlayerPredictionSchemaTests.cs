using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Prediction;
using FishNet.Serializing;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class PlayerPredictionSchemaTests
    {
        private const BindingFlags INSTANCE_FIELDS = BindingFlags.Instance | BindingFlags.Public;
        private const uint SNAPSHOT_TICK = 99u;
        private const string MOVEMENT_DIRECTION = "Movement.Direction";
        private const string MOVEMENT_ROTATION = "Movement.Rotation";
        private const string MOVEMENT_JUMP_REQUEST = "Movement.IsJumpRequested";

        private readonly string[] _derivedFields = { MOVEMENT_DIRECTION, MOVEMENT_ROTATION, MOVEMENT_JUMP_REQUEST };

        // Two adjacent seeds give every bool both values, so a dropped bool fails at least once.
        private static readonly int[] _seeds = { 0, 1 };
        private readonly PlayerEntityStateCopier _playerEntityStateCopier;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PlayerPredictionSchemaTests()
        {
            _playerEntityStateCopier = _testComposition.Get<PlayerEntityStateCopier>();
        }

        [Test]
        public void EveryStateField_SurvivesEntityThroughSnapshotBytesBackToEntity([ValueSource(nameof(_seeds))] int seed)
        {
            PlayerSimulationState source = DistinctState(seed);
            GameEntity sourceEntity = new GameContext().CreateEntity();
            GameEntity restoredEntity = new GameContext().CreateEntity();
            _playerEntityStateCopier.Write(sourceEntity, source);
            PlayerSimulationState readFromEntity = _playerEntityStateCopier.Read(sourceEntity);
            PlayerReconcileSnapshot received = SendThroughBytes(new PlayerReconcileSnapshot(SNAPSHOT_TICK, readFromEntity));
            _playerEntityStateCopier.Write(restoredEntity, received.State);
            PlayerSimulationState restored = _playerEntityStateCopier.Read(restoredEntity);

            List<string> lost = DifferentFields(source, restored, _derivedFields);

            Assert.That(received.Tick, Is.EqualTo(SNAPSHOT_TICK));
            Assert.That(lost, Is.Empty, "Fields lost on the prediction path");
        }

        [Test]
        public void DerivedMovementFields_AreRebuiltTheSameWayLocallyAndFromBytes()
        {
            PlayerSimulationState source = DistinctState(0);
            PlayerReconcileSnapshot local = new PlayerReconcileSnapshot(SNAPSHOT_TICK, source);
            PlayerReconcileSnapshot received = SendThroughBytes(local);

            Assert.That(received.State.Movement.Rotation, Is.EqualTo(quaternion.RotateY(source.Movement.Yaw)));
            Assert.That(received.State.Movement.Direction, Is.EqualTo(float3.zero));
            Assert.That(received.State.Movement.IsJumpRequested, Is.False);
            Assert.That(DifferentFields(local.State, received.State), Is.Empty, "Local snapshot differs from the received one");
        }

        [Test]
        public void SnapshotComparer_SeesAChangeInEverySentField()
        {
            PlayerReconcileSnapshot baseline = new PlayerReconcileSnapshot(SNAPSHOT_TICK, DistinctState(0));
            List<string> unseen = new List<string>();

            foreach (FieldInfo[] path in LeafPaths(typeof(PlayerSimulationState)))
            {
                if (IsUnder(NameOf(path), _derivedFields))
                    continue;

                PlayerReconcileSnapshot changed = baseline;
                object state = changed.State;
                object current = ValueAt(state, path);
                changed.State = (PlayerSimulationState)WithValueAt(state, path, 0, DifferentFrom(current));
                bool isSame = PlayerReconcileSnapshotSerializer.ComparePlayerReconcileSnapshot(baseline, changed);

                if (isSame)
                    unseen.Add(NameOf(path));
            }

            PlayerReconcileSnapshot laterTick = baseline;
            laterTick.Tick++;

            Assert.That(unseen, Is.Empty, "Comparer ignores these fields");
            Assert.That(PlayerReconcileSnapshotSerializer.ComparePlayerReconcileSnapshot(baseline, laterTick), Is.False);
        }

        private PlayerSimulationState DistinctState(int seed)
        {
            return (PlayerSimulationState)new DistinctFieldValues(seed).Create(typeof(PlayerSimulationState));
        }

        private PlayerReconcileSnapshot SendThroughBytes(PlayerReconcileSnapshot snapshot)
        {
            Writer writer = new Writer();
            writer.WritePlayerReconcileSnapshot(snapshot);

            Reader reader = new Reader(writer.GetArraySegment(), null);
            PlayerReconcileSnapshot received = reader.ReadPlayerReconcileSnapshot();

            Assert.That(reader.Remaining, Is.Zero, "Reader did not consume what the writer wrote");

            return received;
        }

        private List<string> DifferentFields(PlayerSimulationState expected, PlayerSimulationState actual, params string[] skipped)
        {
            List<string> different = new List<string>();

            foreach (FieldInfo[] path in LeafPaths(typeof(PlayerSimulationState)))
            {
                string name = NameOf(path);

                if (IsUnder(name, skipped))
                    continue;

                object expectedValue = ValueAt(expected, path);
                object actualValue = ValueAt(actual, path);

                if (Equals(expectedValue, actualValue) == false)
                    different.Add($"{name}: expected {expectedValue}, got {actualValue}");
            }

            return different;
        }

        private IEnumerable<FieldInfo[]> LeafPaths(Type type)
        {
            foreach (FieldInfo field in type.GetFields(INSTANCE_FIELDS).OrderBy(field => field.MetadataToken))
            {
                bool isLeaf = field.FieldType.IsPrimitive || field.FieldType.IsEnum;

                if (isLeaf)
                {
                    yield return new[] { field };

                    continue;
                }

                foreach (FieldInfo[] nested in LeafPaths(field.FieldType))
                    yield return new[] { field }.Concat(nested).ToArray();
            }
        }

        private string NameOf(FieldInfo[] path)
        {
            return string.Join(".", path.Select(field => field.Name));
        }

        private bool IsUnder(string name, IEnumerable<string> parents)
        {
            return parents.Any(parent => name == parent || name.StartsWith(parent + ".", StringComparison.Ordinal));
        }

        private object ValueAt(object owner, FieldInfo[] path)
        {
            object value = owner;

            foreach (FieldInfo field in path)
                value = field.GetValue(value);

            return value;
        }

        private object WithValueAt(object owner, FieldInfo[] path, int depth, object value)
        {
            FieldInfo field = path[depth];
            bool isLast = depth == path.Length - 1;
            object fieldValue = isLast ? value : WithValueAt(field.GetValue(owner), path, depth + 1, value);
            field.SetValue(owner, fieldValue);

            return owner;
        }

        private object DifferentFrom(object value)
        {
            if (value is bool flag)
                return flag == false;

            if (value is float number)
                return number + 1f;

            Type type = value.GetType();

            if (type.IsEnum)
            {
                Type underlying = Enum.GetUnderlyingType(type);
                long next = Convert.ToInt64(Convert.ChangeType(value, underlying)) + 1;

                return Enum.ToObject(type, next);
            }

            return Convert.ChangeType(Convert.ToInt64(value) + 1, type);
        }
    }
}
