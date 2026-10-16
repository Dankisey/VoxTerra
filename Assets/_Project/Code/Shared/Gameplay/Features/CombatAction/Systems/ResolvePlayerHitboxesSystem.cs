using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Systems
{
    public sealed class ResolvePlayerHitboxesSystem : IteratingSystem
    {
        private readonly MovementSettings _settings;

        public ResolvePlayerHitboxesSystem(Contexts contexts, MovementSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Player, GameMatcher.CapsuleShape))
        {
            _settings = settings;
        }

        protected override void Execute(GameEntity player)
        {
            BodyHitbox hitbox = HitboxOf(player);
            bool isSame = player.hasBodyHitbox && player.bodyHitbox.Value.Equals(hitbox);

            if (isSame == false)
                player.ReplaceBodyHitbox(hitbox);
        }

        private BodyHitbox HitboxOf(GameEntity player)
        {
            BodyHitbox standing = _settings.PlayerHitbox;
            bool isGliding = player.hasGlide && player.glide.Value.IsOpen && _settings.Glide != null;
            bool isSwimming = player.isSwimming && _settings.Swim != null;

            if (isGliding == false && isSwimming == false)
                return standing;

            float pivotHeight = isGliding ? _settings.Glide.LyingHitboxCenterHeight : _settings.Swim.LyingHitboxCenterHeight;

            return standing.TippedForward(pivotHeight);
        }
    }
}
