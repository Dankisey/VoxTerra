using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.Net.Replication;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net.Prediction;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class PlayerPresentationReaderTests
    {
        private const float RADIUS = 0.4f;
        private const float HEIGHT = 1.9375f;
        private const byte FIRST_PART = 1;
        private const byte OTHER_HEAD = 7;
        private const int HEAD_SLOT = 0;
        private const int SLOT_COUNT = CharacterCatalogLimits.MAIN_SLOT_COUNT;
        private const uint ACTION_STARTED_AT_TICK = 40u;
        private const uint PHASE_STARTED_AT_TICK = 44u;
        private const uint PHASE_ENDS_AT_TICK = 50u;
        private const ushort KATANA = (ushort)CombatActionId.Katana;

        private readonly float2 _replicatedLook = new float2(0.5f, -0.2f);
        private readonly float2 _commandLook = new float2(1.25f, 0.3f);

        private GameContext _game;
        private readonly ReplicatedComponentCatalog _replicatedComponentCatalog;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PlayerPresentationReaderTests()
        {
            _replicatedComponentCatalog = _testComposition.Get<ReplicatedComponentCatalog>();
        }

        [SetUp]
        public void SetUp()
        {
            _game = new Contexts().game;
        }

        [Test]
        public void Readiness_WaitsForBothShapeAndAppearance_InAnyArrivalOrder()
        {
            GameEntity shapeFirst = _game.CreateEntity();
            GameEntity appearanceFirst = _game.CreateEntity();
            PlayerPresentationReader shapeFirstReader = ReaderOf(shapeFirst);
            PlayerPresentationReader appearanceFirstReader = ReaderOf(appearanceFirst);

            Assert.That(shapeFirstReader.IsReady, Is.False, "An empty mirror is not ready");

            shapeFirst.AddCapsuleShape(RADIUS, HEIGHT);
            appearanceFirst.AddAppearance(FullAppearance());

            Assert.That(shapeFirstReader.IsReady, Is.False, "Shape alone is not enough");
            Assert.That(appearanceFirstReader.IsReady, Is.False, "Appearance alone is not enough");

            shapeFirst.AddAppearance(FullAppearance());
            appearanceFirst.AddCapsuleShape(RADIUS, HEIGHT);

            Assert.That(shapeFirstReader.IsReady, Is.True);
            Assert.That(appearanceFirstReader.IsReady, Is.True);
            Assert.That(shapeFirstReader.Shape.Height, Is.EqualTo(HEIGHT));
            Assert.That(shapeFirstReader.Shape.Radius, Is.EqualTo(RADIUS));
        }

        [Test]
        public void Readiness_IgnoresAnAppearanceWithMissingParts()
        {
            GameEntity entity = _game.CreateEntity();
            entity.AddCapsuleShape(RADIUS, HEIGHT);
            entity.AddAppearance(default(AppearanceSet));

            Assert.That(ReaderOf(entity).IsReady, Is.False);
        }

        [Test]
        public void OwnPredictedPlayer_SeesTheActionStartTick_AndAnObserverDoesNot()
        {
            GameEntity own = WithAction(_game.CreateEntity());
            own.isLocalPlayer = true;
            own.isPredictedMovement = true;
            GameEntity remote = WithAction(_game.CreateEntity());

            bool ownHasAction = ReaderOf(own).TryGetVisibleAction(out VisibleCombatAction ownAction);
            bool remoteHasAction = ReaderOf(remote).TryGetVisibleAction(out VisibleCombatAction remoteAction);

            Assert.That(ReaderOf(own).IsOwner, Is.True);
            Assert.That(ReaderOf(remote).IsOwner, Is.False);
            Assert.That(ownHasAction, Is.True);
            Assert.That(remoteHasAction, Is.True);
            Assert.That(ownAction.HasStartedAtTick, Is.True);
            Assert.That(ownAction.StartedAtTick, Is.EqualTo(ACTION_STARTED_AT_TICK));
            Assert.That(ownAction.PhaseEndsAtTick, Is.EqualTo(PHASE_ENDS_AT_TICK));
            Assert.That(remoteAction.HasStartedAtTick, Is.False, "Observers do not know the start tick");
        }

        [Test]
        public void Look_ComesFromTheFreshCommand_WhenPredicted_AndFromTheReplicatedLookOtherwise()
        {
            GameEntity predicted = _game.CreateEntity();
            predicted.isPredictedMovement = true;
            predicted.AddInput(new InputCommand(1u, float2.zero, _commandLook.x, _commandLook.y, false));
            predicted.AddLook(_replicatedLook);
            GameEntity mirror = _game.CreateEntity();
            mirror.AddLook(_replicatedLook);
            GameEntity empty = _game.CreateEntity();

            Assert.That(ReaderOf(predicted).Look, Is.EqualTo(_commandLook));
            Assert.That(ReaderOf(mirror).Look, Is.EqualTo(_replicatedLook));
            Assert.That(ReaderOf(empty).Look, Is.EqualTo(float2.zero));
        }

        [Test]
        public void AppearanceAndLookChanges_ReachTheMirrorThroughReplication()
        {
            GameEntity server = _game.CreateEntity();
            server.AddAppearance(FullAppearance());
            server.AddLook(_replicatedLook);
            GameEntity mirror = new Contexts().game.CreateEntity();
            ReplicationWriter packet = new ReplicationWriter();
            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(_replicatedComponentCatalog);
            tracker.Track(server);

            tracker.WriteEverything(packet);
            ApplyTo(mirror, packet);
            AppearanceSet changed = FullAppearance();
            changed.SetMainPart(HEAD_SLOT, OTHER_HEAD);
            server.ReplaceAppearance(changed);
            server.ReplaceLook(_commandLook);
            bool hasChanges = tracker.TryWriteChanges(packet);
            ApplyTo(mirror, packet);

            Assert.That(hasChanges, Is.True);
            Assert.That(ReaderOf(mirror).Appearance.MainPart(HEAD_SLOT), Is.EqualTo(OTHER_HEAD));
            Assert.That(ReaderOf(mirror).Look, Is.EqualTo(_commandLook));
        }

        private PlayerPresentationReader ReaderOf(GameEntity entity)
        {
            return new PlayerPresentationReader(new FixedPlayerEntity(entity), null,
                characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(),
                combatModeRulesDependency: _testComposition.Get<CombatModeRules>(),
                playerEntityStateCopierDependency: _testComposition.Get<PlayerEntityStateCopier>()
            );
        }

        private GameEntity WithAction(GameEntity entity)
        {
            entity.AddCombatActionState(new CombatActionState
            {
                ActionId = KATANA,
                ActionStartedAtTick = ACTION_STARTED_AT_TICK,
                PhaseStartedAtTick = PHASE_STARTED_AT_TICK,
                PhaseEndsAtTick = PHASE_ENDS_AT_TICK
            });

            return entity;
        }

        private AppearanceSet FullAppearance()
        {
            AppearanceSet appearance = default(AppearanceSet);

            for (int slot = 0; slot < SLOT_COUNT; slot++)
                appearance.SetMainPart(slot, FIRST_PART);

            return appearance;
        }

        private void ApplyTo(GameEntity mirror, ReplicationWriter packet)
        {
            _testComposition.Get<ReplicatedChangeApplier>().Apply(packet.WrittenBytes, mirror,
                _testComposition.Get<ReplicatedComponentCatalog>(),
                _testComposition.Get<ReplicatedChangeApplier>().NothingSkipped);
        }
    }
}
