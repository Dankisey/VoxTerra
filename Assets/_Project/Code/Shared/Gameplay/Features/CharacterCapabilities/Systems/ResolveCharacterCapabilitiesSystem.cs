using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;

namespace _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems
{
    public sealed class ResolveCharacterCapabilitiesSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly WindupTracking _windupTracking;

        public ResolveCharacterCapabilitiesSystem(Contexts contexts, CombatCatalog catalog,
            CharacterCapabilityRules characterCapabilityRulesDependency,
            WindupTracking windupTrackingDependency
        )
            : base(contexts.game, GameMatcher.AnyOf(GameMatcher.CapsuleShape, GameMatcher.CombatActionState)
                .NoneOf(GameMatcher.ClientMirror)
            )
        {
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _windupTracking = windupTrackingDependency;
            _game = contexts.game;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            CombatActionState action = entity.hasCombatActionState ? entity.combatActionState.Value : default(CombatActionState);
            ClimbState climb = entity.hasClimb ? entity.climb.Value : default(ClimbState);
            bool isGliding = entity.hasGlide && entity.glide.Value.IsOpen;
            bool hasTrackedAim = entity.hasMobAimPoint || IsTrackingInWindup(entity, action);
            bool isHeldOrThrown = entity.hasHeldBody || entity.hasThrownBody;
            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(
                entity.isDead, action, climb, entity.isSwimming, isGliding, hasTrackedAim, IsRooted(entity, action), isHeldOrThrown
            );

            entity.isCanMove = capabilities.CanMove;
            entity.isCanTurnToLookGoal = capabilities.CanTurnToLookGoal;
            entity.isCanPerformCombatActions = capabilities.CanPerformCombatActions;
            entity.isCanPerformLandOnlyActions = capabilities.CanPerformLandOnlyActions;
            entity.isCanJump = capabilities.CanJump;
            entity.isAlive = capabilities.IsAlive;
        }

        private bool IsRooted(GameEntity entity, CombatActionState action)
        {
            bool hasCreatureAction = entity.isMob && action.ActionId != (ushort)CombatActionId.None;

            if (hasCreatureAction == false)
                return false;

            CombatActionDefinition definition = _catalog.Definitions.ActionById(action.DefinitionId);

            if (definition == null)
                return false;

            bool isLeaping = definition.HasLeap && action.PhaseIndex == (byte)CombatActionPhase.Windup && entity.isGrounded == false;

            return isLeaping || definition.IsRootedIn((CombatActionPhase)action.PhaseIndex);
        }

        private bool IsTrackingInWindup(GameEntity entity, CombatActionState action)
        {
            bool isCreatureWindup = entity.isMob && action.PhaseIndex == (byte)CombatActionPhase.Windup;

            if (isCreatureWindup == false)
                return false;

            CombatActionDefinition definition = _catalog.Definitions.ActionById(action.DefinitionId);

            if (definition == null || definition.TracksTargetInWindup == false)
                return false;

            return _windupTracking.IsTracking(action, definition, (uint)_game.simulationTick.Value);
        }
    }
}
