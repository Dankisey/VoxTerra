using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using NUnit.Framework;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CharacterCapabilitiesTests
    {
        private const float BODY_RADIUS = 0.4f;
        private const float BODY_HEIGHT = 2f;
        private const uint STAGGER_START_TICK = 10u;
        private const int STAGGER_TICKS = 10;

        [TestCase(CombatActionPhase.Windup)]
        [TestCase(CombatActionPhase.Active)]
        [TestCase(CombatActionPhase.Recovery)]
        [TestCase(CombatActionPhase.Finish)]
        [TestCase(CombatActionPhase.Draw)]
        [TestCase(CombatActionPhase.Hold)]
        [TestCase(CombatActionPhase.Release)]
        public void OngoingAttack_KeepsActionInstructionsAllowed(CombatActionPhase phase)
        {
            CombatActionState action = new CombatActionState
            {
                ActionId = (ushort)CombatActionId.Katana,
                PhaseIndex = (byte)phase
            };

            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(false, action, default(ClimbState));

            Assert.That(capabilities.IsAlive, Is.True);
            Assert.That(capabilities.CanPerformCombatActions, Is.True);
        }

        [Test]
        public void Stagger_BlocksActionsButStillBuffersPresses()
        {
            CombatActionState staggered = CombatActionStateMachine.Staggered(CombatActionStateMachine.Idle, STAGGER_START_TICK, STAGGER_TICKS);

            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(false, staggered, default(ClimbState));

            Assert.That(capabilities.CanPerformCombatActions, Is.False);
            Assert.That(capabilities.CanBufferCombatInput, Is.True, "нажатие дождётся конца прерывания");
        }

        [Test]
        public void OnTheWall_NeitherActsNorBuffersPresses()
        {
            ClimbState climbing = new ClimbState { Mode = ClimbMode.Climbing, Wall = ClimbWallSide.PositiveZ };

            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(false, CombatActionStateMachine.Idle, climbing);

            Assert.That(capabilities.CanMove, Is.True);
            Assert.That(capabilities.CanPerformCombatActions, Is.False);
            Assert.That(capabilities.CanBufferCombatInput, Is.False, "на стене руки заняты");
        }

        [Test]
        public void Dodge_BlocksJumpAndKeepsTheLivingBodyAllowed()
        {
            CombatActionState dodge = new CombatActionState
            {
                ActionId = (ushort)CombatActionId.Dodge,
                PhaseIndex = (byte)CombatActionPhase.Dodge
            };

            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(false, dodge, default(ClimbState));

            Assert.That(capabilities.IsAlive, Is.True);
            Assert.That(capabilities.CanMove, Is.True);
            Assert.That(capabilities.CanPerformCombatActions, Is.True);
            Assert.That(capabilities.CanJump, Is.False);
        }

        [Test]
        public void Stagger_BlocksControlAndKeepsBodySimulationAllowed()
        {
            Contexts contexts = new Contexts();
            GameEntity character = contexts.game.CreateEntity();
            character.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            character.AddCombatActionState(
                CombatActionStateMachine.Staggered(CombatActionStateMachine.Idle, STAGGER_START_TICK, STAGGER_TICKS)
            );
            ResolveCharacterCapabilitiesSystem resolver = new ResolveCharacterCapabilitiesSystem(contexts);

            resolver.Execute();

            Assert.That(character.isCanMove, Is.False);
            Assert.That(character.isCanPerformCombatActions, Is.False);
            Assert.That(character.isCanJump, Is.False);
            Assert.That(character.isAlive, Is.True);
        }

        [Test]
        public void DeadPhase_BlocksTheBodyEvenBeforeTheDeadFlagArrives()
        {
            Contexts contexts = new Contexts();
            GameEntity character = contexts.game.CreateEntity();
            character.AddCombatActionState(new CombatActionState { PhaseIndex = (byte)CombatActionPhase.Dead });
            ResolveCharacterCapabilitiesSystem resolver = new ResolveCharacterCapabilitiesSystem(contexts);

            resolver.Execute();

            Assert.That(character.isDead, Is.False);
            Assert.That(character.isCanMove, Is.False);
            Assert.That(character.isCanPerformCombatActions, Is.False);
            Assert.That(character.isCanJump, Is.False);
            Assert.That(character.isAlive, Is.False);
        }

        [Test]
        public void NeutralBodyWithoutAction_AllowsMovementJumpAndSimulation()
        {
            Contexts contexts = new Contexts();
            GameEntity character = contexts.game.CreateEntity();
            character.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            ResolveCharacterCapabilitiesSystem resolver = new ResolveCharacterCapabilitiesSystem(contexts);

            resolver.Execute();

            Assert.That(character.isCanMove, Is.True);
            Assert.That(character.isCanPerformCombatActions, Is.True);
            Assert.That(character.isCanJump, Is.True);
            Assert.That(character.isAlive, Is.True);
        }

        [Test]
        public void OnTheWall_BodyMovesButCombatActionsAreBlocked()
        {
            Contexts contexts = new Contexts();
            GameEntity character = contexts.game.CreateEntity();
            character.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            character.AddClimb(new ClimbState { Mode = ClimbMode.Climbing, Wall = ClimbWallSide.PositiveZ });
            ResolveCharacterCapabilitiesSystem resolver = new ResolveCharacterCapabilitiesSystem(contexts);

            resolver.Execute();

            Assert.That(character.isCanMove, Is.True);
            Assert.That(character.isCanPerformCombatActions, Is.False, "на стене руки заняты");
            Assert.That(character.isAlive, Is.True);
        }

        [Test]
        public void ClientMirror_DoesNotReceiveServerCapabilities()
        {
            Contexts contexts = new Contexts();
            GameEntity character = contexts.game.CreateEntity();
            character.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            character.AddCombatActionState(CombatActionStateMachine.Idle);
            character.isClientMirror = true;
            ResolveCharacterCapabilitiesSystem resolver = new ResolveCharacterCapabilitiesSystem(contexts);

            resolver.Execute();

            Assert.That(character.isCanMove, Is.False);
            Assert.That(character.isCanPerformCombatActions, Is.False);
            Assert.That(character.isCanJump, Is.False);
            Assert.That(character.isAlive, Is.False);
        }
    }
}
