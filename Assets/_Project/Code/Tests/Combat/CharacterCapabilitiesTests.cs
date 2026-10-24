using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CharacterCapabilitiesTests
    {
        private const bool NOT_SWIMMING = false;
        private const bool SWIMMING = true;
        private const bool NOT_GLIDING = false;
        private const bool GLIDING = true;

        private const float BODY_RADIUS = 0.4f;
        private const float BODY_HEIGHT = 2f;
        private const uint STAGGER_START_TICK = 10u;
        private const int STAGGER_TICKS = 10;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CharacterCapabilitiesTests()
        {
            _characterCapabilityRules = _testComposition.Get<CharacterCapabilityRules>();
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
        }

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

            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(false, action, default(ClimbState), NOT_SWIMMING, NOT_GLIDING);

            Assert.That(capabilities.IsAlive, Is.True);
            Assert.That(capabilities.CanPerformCombatActions, Is.True);
        }

        [Test]
        public void Stagger_BlocksActionsButStillBuffersPresses()
        {
            CombatActionState staggered = _combatActionStateMachine.Staggered(_combatActionStateMachine.Idle, STAGGER_START_TICK, STAGGER_TICKS);

            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(false, staggered, default(ClimbState), NOT_SWIMMING, NOT_GLIDING);

            Assert.That(capabilities.CanPerformCombatActions, Is.False);
            Assert.That(capabilities.CanBufferCombatInput, Is.True, "Input waits until interruption ends");
        }

        [Test]
        public void Swimming_KeepsWaterActionsButClosesLandOnlyOnes()
        {
            CombatActionDefinition strike = _combatActionDefinitionCreator.Create(1).WithUsableInWater();
            CombatActionDefinition dash = _combatActionDefinitionCreator.Create(2);

            CharacterCapabilityState swimming = _characterCapabilityRules.Resolve(false, _combatActionStateMachine.Idle, default(ClimbState), SWIMMING, NOT_GLIDING);
            CharacterCapabilityState onLand = _characterCapabilityRules.Resolve(false, _combatActionStateMachine.Idle, default(ClimbState), NOT_SWIMMING, NOT_GLIDING);

            Assert.That(swimming.CanPerformCombatActions, Is.True);
            Assert.That(swimming.CanPerformLandOnlyActions, Is.False);
            Assert.That(_characterCapabilityRules.CanStart(swimming, strike), Is.True);
            Assert.That(_characterCapabilityRules.CanStart(swimming, dash), Is.False);
            Assert.That(_characterCapabilityRules.CanStart(onLand, dash), Is.True);
            Object.DestroyImmediate(strike);
            Object.DestroyImmediate(dash);
        }

        [Test]
        public void OnTheWall_NeitherActsNorBuffersPresses()
        {
            ClimbState climbing = new ClimbState { Mode = ClimbMode.Climbing, Wall = ClimbWallSide.PositiveZ };

            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(false, _combatActionStateMachine.Idle, climbing, NOT_SWIMMING, NOT_GLIDING);

            Assert.That(capabilities.CanMove, Is.True);
            Assert.That(capabilities.CanPerformCombatActions, Is.False);
            Assert.That(capabilities.CanBufferCombatInput, Is.False, "Hands are busy on the wall");
        }

        [Test]
        public void OnTheGlider_NeitherActsNorBuffersPresses()
        {
            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(false, _combatActionStateMachine.Idle, default(ClimbState), NOT_SWIMMING, GLIDING);

            Assert.That(capabilities.CanMove, Is.True);
            Assert.That(capabilities.CanPerformCombatActions, Is.False);
            Assert.That(capabilities.CanBufferCombatInput, Is.False, "Hands hold the ledge");
        }

        [Test]
        public void Dodge_BlocksJumpAndKeepsTheLivingBodyAllowed()
        {
            CombatActionState dodge = new CombatActionState
            {
                ActionId = (ushort)CombatActionId.Dodge,
                PhaseIndex = (byte)CombatActionPhase.Dodge
            };

            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(false, dodge, default(ClimbState), NOT_SWIMMING, NOT_GLIDING);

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
            character.AddCombatActionState(_combatActionStateMachine.Staggered(_combatActionStateMachine.Idle, STAGGER_START_TICK, STAGGER_TICKS)
            );
            ResolveCharacterCapabilitiesSystem resolver = new ResolveCharacterCapabilitiesSystem(contexts, ScriptableObject.CreateInstance<CombatCatalog>(),
                characterCapabilityRulesDependency: _characterCapabilityRules,
                windupTrackingDependency: _testComposition.Get<WindupTracking>());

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
            ResolveCharacterCapabilitiesSystem resolver = new ResolveCharacterCapabilitiesSystem(contexts, ScriptableObject.CreateInstance<CombatCatalog>(),
                characterCapabilityRulesDependency: _characterCapabilityRules,
                windupTrackingDependency: _testComposition.Get<WindupTracking>());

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
            ResolveCharacterCapabilitiesSystem resolver = new ResolveCharacterCapabilitiesSystem(contexts, ScriptableObject.CreateInstance<CombatCatalog>(),
                characterCapabilityRulesDependency: _characterCapabilityRules,
                windupTrackingDependency: _testComposition.Get<WindupTracking>());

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
            ResolveCharacterCapabilitiesSystem resolver = new ResolveCharacterCapabilitiesSystem(contexts, ScriptableObject.CreateInstance<CombatCatalog>(),
                characterCapabilityRulesDependency: _characterCapabilityRules,
                windupTrackingDependency: _testComposition.Get<WindupTracking>()
            );

            resolver.Execute();

            Assert.That(character.isCanMove, Is.True);
            Assert.That(character.isCanPerformCombatActions, Is.False, "Hands are busy on the wall");
            Assert.That(character.isAlive, Is.True);
        }

        [Test]
        public void ClientMirror_DoesNotReceiveServerCapabilities()
        {
            Contexts contexts = new Contexts();
            GameEntity character = contexts.game.CreateEntity();
            character.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            character.AddCombatActionState(_combatActionStateMachine.Idle);
            character.isClientMirror = true;
            ResolveCharacterCapabilitiesSystem resolver = new ResolveCharacterCapabilitiesSystem(contexts, ScriptableObject.CreateInstance<CombatCatalog>(),
                characterCapabilityRulesDependency: _characterCapabilityRules,
                windupTrackingDependency: _testComposition.Get<WindupTracking>());

            resolver.Execute();

            Assert.That(character.isCanMove, Is.False);
            Assert.That(character.isCanPerformCombatActions, Is.False);
            Assert.That(character.isCanJump, Is.False);
            Assert.That(character.isAlive, Is.False);
        }
    }
}
