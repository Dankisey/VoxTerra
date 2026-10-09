using System;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Tests.Infrastructure;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.Net
{
    /// <summary>Репликатор возит помеченные компоненты из серверной сущности в зеркало так, что зеркало от неё не отличить.</summary>
    /// <remarks>
    /// Всё без сети: снимок изменений и применение к другой сущности — чистые функции, а сокет
    /// между ними только переносит байты. Сервер и клиент — два отдельных контекста, как два процесса.
    /// Статусы берутся из настоящего стартового каталога: буфер статусов держится на буферах
    /// фиксированного размера, и их перенос — самое хрупкое место.
    /// </remarks>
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

        [SetUp]
        public void SetUp()
        {
            _server = new Contexts().game;
            _client = new Contexts().game;
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateM5Baseline());
            _replicated = ReplicatedComponentCatalog.Game;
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
            Assert.That(_replicated.IsReplicated(GameComponentsLookup.Position), Is.False, "позицию возит NetworkTransform");
            Assert.That(_replicated.IsReplicated(GameComponentsLookup.NetworkId), Is.False, "номер едет полем до спавна");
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
            Assert.That(mirror.isPlayer, Is.True, "флаг тоже компонент");
            Assert.That(mirror.combatActionState.Value.ActionId, Is.EqualTo(ACTION_ID));
            Assert.That(mirror.combatActionState.Value.PhaseIndex, Is.EqualTo(ACTION_PHASE));
            Assert.That(mirror.combatActionState.Value.PhaseStartedAtTick, Is.EqualTo(PHASE_STARTED_AT_TICK));
            Assert.That(mirror.combatActionState.Value.LockedYaw, Is.EqualTo(LOCKED_YAW));
            Assert.That(mirror.hasPosition, Is.False, "позиция не помечена и ехать не должна");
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
            Assert.That(freshMirror.hasTeamId, Is.False, "команду переписали тем же значением — ехать нечему");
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

            Assert.That(lateMirror.teamId.Value, Is.EqualTo(OTHER_TEAM), "следующее отличие обязано довезти новичка до остальных");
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
            ReplicatedChangeApplier.Apply(_packet.Written, ownMirror, _replicated, OwnerPredictedComponents.Indices);

            Assert.That(ownMirror.health.Current, Is.EqualTo(FULL_HEALTH), "здоровье своего персонажа ведёт сверка");
            Assert.That(ownMirror.teamId.Value, Is.EqualTo(OTHER_TEAM), "команду предсказание не ведёт — её привозит репликатор");
        }

        [Test]
        public void SkippedComponentBeforeAnApplied_TheNextOneIsReadFromItsStart()
        {
            GameEntity server = CreateServerCombatant();
            GameEntity ownMirror = _client.CreateEntity();
            ownMirror.AddHealth(FULL_HEALTH, FULL_HEALTH);
            ReplicatedEntityTracker tracker = Track(server);

            tracker.WriteEverything(_packet);
            ReplicatedChangeApplier.Apply(_packet.Written, ownMirror, _replicated, OwnerPredictedComponents.Indices);

            Assert.That(ownMirror.health.Current, Is.EqualTo(FULL_HEALTH), "здоровье своего персонажа пропущено");
            Assert.That(ownMirror.hasCombatActionState, Is.False, "состояние действия своего персонажа пропущено");
            Assert.That(ownMirror.teamId.Value, Is.EqualTo(TEAM), "команда после пропущенных прочитана с начала");
            AssertSameStatuses(server, ownMirror);
        }

        [Test]
        public void PacketCutInsideASkippedComponent_FailsLoudly()
        {
            GameEntity server = CreateServerCombatant();
            GameEntity ownMirror = _client.CreateEntity();
            ReplicatedEntityTracker tracker = Track(server);
            tracker.WriteEverything(_packet);
            int cutAtHealth = HeaderEndOf(_packet.Written, GameComponentsLookup.Health) + 1;
            ArraySegment<byte> cut = new ArraySegment<byte>(_packet.Written.Array, 0, cutAtHealth);

            Assert.Throws<InvalidOperationException>(() => ReplicatedChangeApplier.Apply(cut, ownMirror, _replicated, OwnerPredictedComponents.Indices));
        }

        [Test]
        public void EveryCodec_KnowsTheExactLengthItWrites()
        {
            GameEntity server = CreateServerCombatant();

            foreach (int index in _replicated.Indices)
            {
                ReplicatedComponentCodec codec = _replicated.CodecOf(index);
                IComponent component = server.CreateComponent(index, codec.Type);
                ReplicationWriter writer = new ReplicationWriter();

                codec.Write(writer, component);

                Assert.That(codec.EncodedLength, Is.EqualTo(writer.Length), codec.Type.Name);
            }
        }

        /// <remarks>
        /// Пропуск не создаёт компонент и не разбирает поля: на свои предсказанные компоненты владелец
        /// получает пакет каждый тик. Полное применение кодеками из генератора тоже обходится без
        /// упаковки, а компонент Entitas берёт из пула. Остаётся одно выделение — сам читатель пакета.
        /// </remarks>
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
            ReplicatedChangeApplier.Apply(_packet.Written, ownMirror, _replicated, OwnerPredictedComponents.Indices);

            // Второе применение наполняет пул компонентов Entitas: первая замена ещё создаёт компонент.
            ReplicatedChangeApplier.Apply(_packet.Written, otherMirror, _replicated, ReplicatedChangeApplier.NothingSkipped);
            ReplicatedChangeApplier.Apply(_packet.Written, otherMirror, _replicated, ReplicatedChangeApplier.NothingSkipped);

            int skipped = AllocationCounter.Count(() => ReplicatedChangeApplier.Apply(_packet.Written, ownMirror, _replicated, OwnerPredictedComponents.Indices), PACKETS);
            int applied = AllocationCounter.Count(() => ReplicatedChangeApplier.Apply(_packet.Written, otherMirror, _replicated, ReplicatedChangeApplier.NothingSkipped), PACKETS);

            Assert.That(skipped, Is.LessThanOrEqualTo(ALLOWED_ALLOCATIONS_PER_PACKET * PACKETS), "пропуск разбирает компоненты, которые выбросит");
            Assert.That(applied, Is.LessThanOrEqualTo(ALLOWED_ALLOCATIONS_PER_PACKET * PACKETS), "применение выделяет память на поле");
        }

        /// <remarks>Сервер пишет изменения каждой сущности каждый тик. Значения чередуются, чтобы запись не отсеялась как повтор.</remarks>
        [Test]
        public void ServerChanges_AreWrittenWithoutGarbage()
        {
            const int ROUNDS = 200;
            AssertCounterSeesAllocations();
            GameEntity server = CreateServerCombatant();
            ReplicatedEntityTracker tracker = Track(server);
            CombatActionState action = server.combatActionState.Value;
            WriteHurtChange(server, tracker, action, ROUNDS);

            int allocations = AllocationCounter.Count(() => WriteHurtChange(server, tracker, action, ROUNDS), 1);

            Assert.That(allocations, Is.Zero, "запись изменений выделяет память");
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
                    Assert.Fail("изменение не попало в пакет");
            }
        }

        private static void AssertCounterSeesAllocations()
        {
            int allocations = AllocationCounter.Count(() => GC.KeepAlive(new object()), 1);

            Assert.That(allocations, Is.GreaterThan(0), "счётчик выделений ничего не видит: проверка без него бессмысленна");
        }

        /// <summary>Конец заголовка (номер и операция) нужного компонента в пакете.</summary>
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

            Assert.Fail("в пакете нет компонента " + wantedIndex);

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
            StatusApplier.Apply(entity, MarkedStatus(), MARKER_NETWORK_ID, STATUS_POTENCY, STATUS_TICK);

            return entity;
        }

        private StatusDefinition MarkedStatus()
        {
            foreach (StatusDefinition status in _catalog.Definitions.Statuses)
            {
                if (status != null && status.name == MARKED_STATUS_NAME)
                    return status;
            }

            Assert.Fail("в стартовом каталоге нет статуса " + MARKED_STATUS_NAME);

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
            ReplicatedChangeApplier.Apply(_packet.Written, mirror, _replicated, ReplicatedChangeApplier.NothingSkipped);
        }

        private static void AssertSameStatuses(GameEntity server, GameEntity mirror)
        {
            CombatStatusBuffer sent = server.combatStatuses.Value;
            CombatStatusBuffer received = mirror.combatStatuses.Value;

            Assert.That(sent.Count, Is.GreaterThan(0), "без статуса проверять нечего");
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
