using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;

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
            CharacterCapabilityState capabilities = CharacterCapabilityRules.Resolve(entity.isDead, action);

            entity.isCanMove = capabilities.CanMove;
            entity.isCanPerformCombatActions = capabilities.CanPerformCombatActions;
            entity.isCanJump = capabilities.CanJump;
            entity.isAlive = capabilities.IsAlive;
        }
    }
}
