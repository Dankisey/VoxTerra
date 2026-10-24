using System;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Net.Prediction;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Tests.Combat.Defaults;
using _Project.Code.Tests.Infrastructure;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class EntityReplicationTests
    {
        private const string MARKED_STATUS_NAME = "Marked";
        private const uint SERVER_NETWORK_ID = 7u;
        private const uint MARKER_NETWORK_ID = 3u;
        private const uint STATUS_TICK = 100u;
        private const byte TEAM = 4;
        private const byte OTHER_TEAM = 5;
        private const float FULL_HEALTH = 100f;
        private const float HURT_HEALTH = 60f;
        private const ushort ACTION_ID = 2;
        private const byte ACTION_PHASE = 3;
        private const uint PHASE_STARTED_AT_TICK = 1234u;
        private const float LOCKED_YAW = 1.25f;
        private const float STATUS_POTENCY = 1f;

        private GameContext _server;
        private GameContext _client;
        private CombatCatalog _catalog;
        private ReplicatedComponentCatalog _replicated;
        private ReplicationWriter _packet;
        private readonly AllocationCounter _allocationCounter;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly OwnerPredictedComponents _ownerPredictedComponents;
        private readonly ReplicatedChangeApplier _replicatedChangeApplier;
        private readonly StatusApplier _statusApplier;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public EntityReplicationTests()
        {
            _allocationCounter = _testComposition.Get<AllocationCounter>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _ownerPredictedComponents = _testComposition.Get<OwnerPredictedComponents>();
            _replicatedChangeApplier = _testComposition.Get<ReplicatedChangeApplier>();
            _statusApplier = _testComposition.Get<StatusApplier>();
        }

        [SetUp]
        public void SetUp()
        {
            _server = new Contexts().game;
            _client = new Contexts().game;
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _replicated = _testComposition.Get<ReplicatedComponentCatalog>();
            _packet = new ReplicationWriter();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void GameCatalog_ReplicatesMarkedComponentsOnly()
        {
            Assert.That(_replicated.IsReplicated(GameComponentsLookup.Health), Is.True);
            Assert.That(_replicated.IsReplicated(GameComponentsLookup.CombatStatuses), Is.True);
            Assert.That(_replicated.IsReplicated(GameComponentsLookup.Position), Is.False, "NetworkTransform carries position");
            Assert.That(_replicated.IsReplicated(GameComponentsLookup.NetworkId), Is.False, "ID arrives as a field before spawn");
        }

        [Test]
        public void NewViewer_GetsEveryReplicatedComponent_AndNothingElse()
        {
            GameEntity server = CreateServerCombatant();
            GameEntity mirror = _client.CreateEntity();

            ReplicatedEntityTracker tracker = Track(server);
            tracker.WriteEverything(_packet);
            Apply(mirror);

            Assert.That(mirror.health.Current, Is.EqualTo(FULL_HEALTH));
            Assert.That(mirror.teamId.Value, Is.EqualTo(TEAM));
            Assert.That(mirror.isPlayer, Is.True, "Flag is also a component");
            Assert.That(mirror.combatActionState.Value.ActionId, Is.EqualTo(ACTION_ID));
            Assert.That(mirror.combatActionState.Value.PhaseIndex, Is.EqualTo(ACTION_PHASE));
            Assert.That(mirror.combatActionState.Value.PhaseStartedAtTick, Is.EqualTo(PHASE_STARTED_AT_TICK));
            Assert.That(mirror.combatActionState.Value.LockedYaw, Is.EqualTo(LOCKED_YAW));
            Assert.That(mirror.hasPosition, Is.False, "Position is not marked and must not be sent");
            AssertSameStatuses(server, mirror);
        }

        [Test]
        public void ChangedComponent_Travels_AndUnchangedStaysOutOfThePacket()
        {
            GameEntity server = CreateServerCombatant();
            ReplicatedEntityTracker tracker = Track(server);

            server.ReplaceHealth(HURT_HEALTH, FULL_HEALTH);
            server.ReplaceTeamId(TEAM);
            bool hasChanges = tracker.TryWriteChanges(_packet);

            GameEntity freshMirror = _client.CreateEntity();
            Apply(freshMirror);

            Assert.That(hasChanges, Is.True);
            Assert.That(freshMirror.health.Current, Is.EqualTo(HURT_HEALTH));
            Assert.That(freshMirror.hasTeamId, Is.False, "Same team value leaves nothing to send");
        }

        [Test]
        public void SameValueWrittenAgain_SendsNothing()
        {
            GameEntity server = CreateServerCombatant();
            ReplicatedEntityTracker tracker = Track(server);

            server.ReplaceHealth(FULL_HEALTH, FULL_HEALTH);

            Assert.That(tracker.TryWriteChanges(_packet), Is.False);
        }

        [Test]
        public void RemovedFlag_ReachesTheMirror()
        {
            GameEntity server = CreateServerCombatant();
            server.isDead = true;
            GameEntity mirror = _client.CreateEntity();
            ReplicatedEntityTracker tracker = Track(server);
            tracker.WriteEverything(_packet);
            Apply(mirror);

            server.isDead = false;
            _packet.Clear();
            tracker.TryWriteChanges(_packet);
            Apply(mirror);

            Assert.That(mirror.isDead, Is.False);
        }

        [Test]
        public void NewViewer_GetsWhatOthersKnow_NotTheUnsentState()
        {
            GameEntity server = CreateServerCombatant();
            ReplicatedEntityTracker tracker = Track(server);
            server.ReplaceTeamId(OTHER_TEAM);

            GameEntity lateMirror = _client.CreateEntity();
            tracker.WriteEverything(_packet);
            Apply(lateMirror);

            _packet.Clear();
            tracker.TryWriteChanges(_packet);
            Apply(lateMirror);

            Assert.That(lateMirror.teamId.Value, Is.EqualTo(OTHER_TEAM), "Next delta must bring the newcomer up to date");
        }

        [Test]
        public void OwnPredictedComponents_AreLeftToThePrediction()
        {
            GameEntity server = CreateServerCombatant();
            GameEntity ownMirror = _client.CreateEntity();
            ownMirror.AddHealth(FULL_HEALTH, FULL_HEALTH);
            ReplicatedEntityTracker tracker = Track(server);

            server.ReplaceHealth(HURT_HEALTH, FULL_HEALTH);
            server.ReplaceTeamId(OTHER_TEAM);
            tracker.TryWriteChanges(_packet);
            _replicatedChangeApplier.Apply(_packet.WrittenBytes, ownMirror, _replicated, _ownerPredictedComponents.Indices);

            Assert.That(ownMirror.health.Current, Is.EqualTo(FULL_HEALTH), "Reconcile handles owner health");
            Assert.That(ownMirror.teamId.Value, Is.EqualTo(OTHER_TEAM), "Replicator delivers team; prediction does not handle it");
        }

        [Test]
        public void SkippedComponentBeforeAnApplied_TheNextOneIsReadFromItsStart()
        {
            GameEntity server = CreateServerCombatant();
            GameEntity ownMirror = _client.CreateEntity();
            ownMirror.AddHealth(FULL_HEALTH, FULL_HEALTH);
            ReplicatedEntityTracker tracker = Track(server);

            tracker.WriteEverything(_packet);
            _replicatedChangeApplier.Apply(_packet.WrittenBytes, ownMirror, _replicated, _ownerPredictedComponents.Indices);

            Assert.That(ownMirror.health.Current, Is.EqualTo(FULL_HEALTH), "Owner health was skipped");
            Assert.That(ownMirror.hasCombatActionState, Is.False, "Owner action state was skipped");
            Assert.That(ownMirror.teamId.Value, Is.EqualTo(TEAM), "Team after skipped components is read from its start");
            AssertSameStatuses(server, ownMirror);
        }

        [Test]
        public void PacketCutInsideASkippedComponent_FailsLoudly()
        {
            GameEntity server = CreateServerCombatant();
            GameEntity ownMirror = _client.CreateEntity();
            ReplicatedEntityTracker tracker = Track(server);
            tracker.WriteEverything(_packet);
            int cutAtHealth = HeaderEndOf(_packet.WrittenBytes, GameComponentsLookup.Health) + 1;
            ArraySegment<byte> cut = new ArraySegment<byte>(_packet.WrittenBytes.Array, 0, cutAtHealth);

            Assert.Throws<InvalidOperationException>(() => _replicatedChangeApplier.Apply(cut, ownMirror, _replicated, _ownerPredictedComponents.Indices));
        }

        [Test]
        public void EveryCodec_KnowsTheExactLengthItWrites()
        {
            GameEntity server = CreateServerCombatant();

            foreach (int index in _replicated.SortedIndexes)
            {
                ReplicatedComponentCodec codec = _replicated.CodecOf(index);
                IComponent component = server.CreateComponent(index, codec.Type);
                ReplicationWriter writer = new ReplicationWriter();

                codec.Write(writer, component);

                Assert.That(codec.EncodedLength, Is.EqualTo(writer.Length), codec.Type.Name);
            }
        }

        [Test]
        public void MirrorPackets_AreAppliedAndSkippedWithoutGarbage()
        {
            const int PACKETS = 200;
            const int ALLOWED_ALLOCATIONS_PER_PACKET = 1;
            AssertCounterSeesAllocations();
            GameEntity server = CreateServerCombatant();
            ReplicatedEntityTracker tracker = Track(server);
            server.ReplaceHealth(HURT_HEALTH, FULL_HEALTH);
            CombatActionState action = server.combatActionState.Value;
            action.PhaseStartedAtTick++;
            server.ReplaceCombatActionState(action);
            tracker.TryWriteChanges(_packet);
            GameEntity ownMirror = _client.CreateEntity();
            GameEntity otherMirror = _client.CreateEntity();
            _replicatedChangeApplier.Apply(_packet.WrittenBytes, ownMirror, _replicated, _ownerPredictedComponents.Indices);

            WarmUpComponentPool(otherMirror);

            int skipped = _allocationCounter.Count(() => _replicatedChangeApplier.Apply(_packet.WrittenBytes, ownMirror, _replicated, _ownerPredictedComponents.Indices), PACKETS);
            int applied = _allocationCounter.Count(() => _replicatedChangeApplier.Apply(_packet.WrittenBytes, otherMirror, _replicated, _replicatedChangeApplier.NothingSkipped), PACKETS);

            Assert.That(skipped, Is.LessThanOrEqualTo(ALLOWED_ALLOCATIONS_PER_PACKET * PACKETS), "Skipping parses components it discards");
            Assert.That(applied, Is.LessThanOrEqualTo(ALLOWED_ALLOCATIONS_PER_PACKET * PACKETS), "Applying allocates memory per field");
        }

        private void WarmUpComponentPool(GameEntity mirror)
        {
            _replicatedChangeApplier.Apply(_packet.WrittenBytes, mirror, _replicated, _replicatedChangeApplier.NothingSkipped);
            _replicatedChangeApplier.Apply(_packet.WrittenBytes, mirror, _replicated, _replicatedChangeApplier.NothingSkipped);
        }

        [Test]
        public void ServerChanges_AreWrittenWithoutGarbage()
        {
            const int ROUNDS = 200;
            AssertCounterSeesAllocations();
            GameEntity server = CreateServerCombatant();
            ReplicatedEntityTracker tracker = Track(server);
            CombatActionState action = server.combatActionState.Value;
            WriteHurtChange(server, tracker, action, ROUNDS);

            int allocations = _allocationCounter.Count(() => WriteHurtChange(server, tracker, action, ROUNDS), 1);

            Assert.That(allocations, Is.Zero, "Writing changes allocates memory");
        }

        private void WriteHurtChange(GameEntity server, ReplicatedEntityTracker tracker, CombatActionState action, int rounds)
        {
            for (int round = 0; round < rounds; round++)
            {
                float health = round % 2 == 0 ? HURT_HEALTH : FULL_HEALTH;
                action.PhaseStartedAtTick++;
                server.ReplaceHealth(health, FULL_HEALTH);
                server.ReplaceCombatActionState(action);
                _packet.Clear();

                bool hasChanges = tracker.TryWriteChanges(_packet);

                if (hasChanges == false)
                    Assert.Fail("Change was missing from the packet");
            }
        }

        private void AssertCounterSeesAllocations()
        {
            int allocations = _testComposition.Get<AllocationCounter>().Count(() => GC.KeepAlive(new object()), 1);

            Assert.That(allocations, Is.GreaterThan(0), "Allocation counter sees nothing: this check needs it");
        }

        private int HeaderEndOf(ArraySegment<byte> packet, int wantedIndex)
        {
            ReplicationReader reader = new ReplicationReader(packet);

            while (reader.IsAtEnd == false)
            {
                int index = reader.ReadUInt16();
                ReplicationOperation operation = (ReplicationOperation)reader.ReadByte();

                if (index == wantedIndex)
                    return reader.Position;

                if (operation != ReplicationOperation.Removed)
                    reader.Skip(_replicated.CodecOf(index).EncodedLength);
            }

            Assert.Fail("Packet has no component " + wantedIndex);

            return 0;
        }

        private GameEntity CreateServerCombatant()
        {
            CombatActionState action = default(CombatActionState);
            action.ActionId = ACTION_ID;
            action.PhaseIndex = ACTION_PHASE;
            action.PhaseStartedAtTick = PHASE_STARTED_AT_TICK;
            action.LockedYaw = LOCKED_YAW;

            GameEntity entity = _server.CreateEntity();
            entity.AddNetworkId(SERVER_NETWORK_ID);
            entity.isPlayer = true;
            entity.AddPosition(new float3(1f, 2f, 3f));
            entity.AddHealth(FULL_HEALTH, FULL_HEALTH);
            entity.AddLastDamagedTick(0u);
            entity.AddTeamId(TEAM);
            entity.AddCombatActionState(action);
            entity.AddCombatStatuses(default(CombatStatusBuffer));
            _statusApplier.Apply(entity, MarkedStatus(), MARKER_NETWORK_ID, STATUS_POTENCY, STATUS_TICK);

            return entity;
        }

        private StatusDefinition MarkedStatus()
        {
            foreach (StatusDefinition status in _catalog.Definitions.Statuses)
            {
                if (status != null && status.name == MARKED_STATUS_NAME)
                    return status;
            }

            Assert.Fail("Starter catalog has no status " + MARKED_STATUS_NAME);

            return null;
        }

        private ReplicatedEntityTracker Track(GameEntity server)
        {
            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(_replicated);
            tracker.Track(server);

            return tracker;
        }

        private void Apply(GameEntity mirror)
        {
            _replicatedChangeApplier.Apply(_packet.WrittenBytes, mirror, _replicated, _replicatedChangeApplier.NothingSkipped);
        }

        private void AssertSameStatuses(GameEntity server, GameEntity mirror)
        {
            CombatStatusBuffer sent = server.combatStatuses.Value;
            CombatStatusBuffer received = mirror.combatStatuses.Value;

            Assert.That(sent.Count, Is.GreaterThan(0), "No status to test");
            Assert.That(received.Count, Is.EqualTo(sent.Count));

            for (int index = 0; index < sent.Count; index++)
            {
                CombatStatusEntry expected = sent.EntryAt(index);
                CombatStatusEntry actual = received.EntryAt(index);

                Assert.That(actual.StatusId, Is.EqualTo(expected.StatusId));
                Assert.That(actual.SourceNetworkId, Is.EqualTo(expected.SourceNetworkId));
                Assert.That(actual.Stacks, Is.EqualTo(expected.Stacks));
                Assert.That(actual.Potency, Is.EqualTo(expected.Potency));
                Assert.That(actual.AppliedAtTick, Is.EqualTo(expected.AppliedAtTick));
                Assert.That(actual.ExpiresAtTick, Is.EqualTo(expected.ExpiresAtTick));
            }
        }
    }
}
