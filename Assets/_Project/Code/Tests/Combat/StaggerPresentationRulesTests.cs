using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net.Replication;
using NUnit.Framework;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class StaggerPresentationRulesTests
    {
        private const uint NETWORK_ID = 1u;
        private const uint START_TICK = 100u;
        private const int STAGGER_TICKS = 10;
        private const uint END_TICK = START_TICK + STAGGER_TICKS;
        private readonly StaggerPresentationRules _staggerPresentationRules;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public StaggerPresentationRulesTests()
        {
            _staggerPresentationRules = _testComposition.Get<StaggerPresentationRules>();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StaggeredClientMirror_RemainsActiveAfterItsActionDefinitionWasCleared(bool isMob)
        {
            GameEntity server = CreateStaggeredCombatant();
            server.isMob = isMob;
            server.isPlayer = isMob == false;
            GameEntity mirror = MirrorOf(server);

            Assert.That(mirror.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(mirror.combatActionState.Value.DefinitionId, Is.EqualTo((ushort)0));
            Assert.That(mirror.isCanPerformCombatActions, Is.False);
            Assert.That(_staggerPresentationRules.IsActiveAt(mirror, START_TICK), Is.True);
            Assert.That(_staggerPresentationRules.IsActiveAt(mirror, END_TICK - 1u), Is.True);
            Assert.That(_staggerPresentationRules.IsActiveAt(mirror, END_TICK), Is.False);
            Assert.That(mirror.combatActionState.Value.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Stagger));
        }

        [TestCase(START_TICK - 1u, false)]
        [TestCase(START_TICK, true)]
        [TestCase(END_TICK - 1u, true)]
        [TestCase(END_TICK, false)]
        [TestCase(END_TICK + 1u, false)]
        public void Presentation_UsesTheStaggerStartAndEndBoundaries(uint tick, bool isShown)
        {
            GameEntity combatant = CreateStaggeredCombatant();

            Assert.That(_staggerPresentationRules.IsActiveAt(combatant, tick), Is.EqualTo(isShown));
            Assert.That(
                _staggerPresentationRules.IsActiveAt(combatant.combatActionState.Value, combatant.isDead, tick),
                Is.EqualTo(isShown)
            );
        }

        [Test]
        public void PredictedOwnerAndClientMirror_UseTheSameStaggerState()
        {
            GameEntity owner = CreateStaggeredCombatant();
            owner.isPredictedMovement = true;
            GameEntity mirror = MirrorOf(owner);

            Assert.That(_staggerPresentationRules.IsActiveAt(owner, START_TICK), Is.True);
            Assert.That(_staggerPresentationRules.IsActiveAt(mirror, START_TICK), Is.True);
        }

        [Test]
        public void DeadCombatant_DisablesPresentationEvenIfTheStaggerPhaseRemains()
        {
            GameEntity combatant = CreateStaggeredCombatant();
            combatant.isDead = true;

            Assert.That(_staggerPresentationRules.IsActiveAt(combatant, START_TICK), Is.False);
        }

        [TestCase(CombatActionPhase.Neutral)]
        [TestCase(CombatActionPhase.Windup)]
        [TestCase(CombatActionPhase.Active)]
        [TestCase(CombatActionPhase.Dodge)]
        [TestCase(CombatActionPhase.Dead)]
        public void OtherPhases_DoNotActivateStaggerPresentation(CombatActionPhase phase)
        {
            GameEntity combatant = CreateStaggeredCombatant();
            CombatActionState action = combatant.combatActionState.Value;
            action.PhaseIndex = (byte)phase;
            combatant.ReplaceCombatActionState(action);

            Assert.That(_staggerPresentationRules.IsActiveAt(combatant, START_TICK), Is.False);
        }

        [Test]
        public void DisabledCombatant_DoesNotReadItsRemovedComponentsOrActivatePresentation()
        {
            GameEntity combatant = CreateStaggeredCombatant();
            combatant.Destroy();

            Assert.That(_staggerPresentationRules.IsActiveAt(combatant, START_TICK), Is.False);
        }

        [Test]
        public void MissingActionState_DoesNotActivatePresentation()
        {
            GameEntity combatant = new Contexts().game.CreateEntity();

            Assert.That(_staggerPresentationRules.IsActiveAt(combatant, START_TICK), Is.False);
        }

        [Test]
        public void MissingCombatant_DoesNotActivatePresentation()
        {
            Assert.That(_staggerPresentationRules.IsActiveAt(null, START_TICK), Is.False);
        }

        private GameEntity CreateStaggeredCombatant()
        {
            GameEntity entity = new Contexts().game.CreateEntity();
            entity.AddNetworkId(NETWORK_ID);
            entity.AddCombatActionState(
                _testComposition.Get<CombatActionStateMachine>().Staggered(_testComposition.Get<CombatActionStateMachine>().Idle, START_TICK, STAGGER_TICKS)
            );

            return entity;
        }

        private GameEntity MirrorOf(GameEntity server)
        {
            ReplicatedComponentCatalog replicated = _testComposition.Get<ReplicatedComponentCatalog>();
            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(replicated);
            ReplicationWriter packet = new ReplicationWriter();
            GameEntity mirror = new Contexts().game.CreateEntity();
            mirror.isClientMirror = true;

            tracker.Track(server);
            tracker.WriteEverything(packet);
            tracker.Stop();
            _testComposition.Get<ReplicatedChangeApplier>().Apply(packet.WrittenBytes, mirror, replicated, _testComposition.Get<ReplicatedChangeApplier>().NothingSkipped);

            return mirror;
        }
    }
}
