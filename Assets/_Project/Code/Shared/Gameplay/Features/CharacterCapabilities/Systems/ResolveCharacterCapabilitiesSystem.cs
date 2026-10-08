using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems
{
    /// <summary>Единственный владелец производных разрешений серверных персонажей.</summary>
    public sealed class ResolveCharacterCapabilitiesSystem : IteratingSystem
    {
        public ResolveCharacterCapabilitiesSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AnyOf(GameMatcher.CapsuleShape, GameMatcher.CombatActionState)
                .NoneOf(GameMatcher.ClientMirror)
            )
        {
        }

        protected override void Execute(GameEntity entity)
        {
            CombatActionState action = entity.hasCombatActionState ? entity.combatActionState.Value : default(CombatActionState);
            ClimbState climb = entity.hasClimb ? entity.climb.Value : default(ClimbState);
            bool isGliding = entity.hasGlide && entity.glide.Value.IsOpen;
            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(
                entity.isDead, action, climb, entity.isSwimming, isGliding, entity.hasMobAimPoint
            );

            entity.isCanMove = capabilities.CanMove;
            entity.isCanTurnToLookGoal = capabilities.CanTurnToLookGoal;
            entity.isCanPerformCombatActions = capabilities.CanPerformCombatActions;
            entity.isCanPerformLandOnlyActions = capabilities.CanPerformLandOnlyActions;
            entity.isCanJump = capabilities.CanJump;
            entity.isAlive = capabilities.IsAlive;
        }
    }
}
