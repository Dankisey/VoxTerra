using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Systems
{
    public sealed class ResolveMobHitboxesSystem : IteratingSystem
    {
        private readonly MobSettings _settings;

        public ResolveMobHitboxesSystem(Contexts contexts, MobSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.MobSpeciesId).NoneOf(GameMatcher.ClientMirror))
        {
            _settings = settings;
        }

        protected override void Execute(GameEntity mob)
        {
            MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);

            if (species == null)
                return;

            BodyHitbox hitbox = HitboxOf(mob, species);
            bool isSame = mob.hasBodyHitbox && mob.bodyHitbox.Value.Equals(hitbox);

            if (isSame == false)
                mob.ReplaceBodyHitbox(hitbox);
        }

        private static BodyHitbox HitboxOf(GameEntity mob, MobSpeciesDefinition species)
        {
            bool hasAction = mob.hasCombatActionState && mob.combatActionState.Value.ActionId != (ushort)CombatActionId.None;
            bool isLying = mob.isSwimming && species.SwimmingHitboxPivotHeight > 0f && hasAction == false;

            return isLying ? species.Hitbox.TippedForward(species.SwimmingHitboxPivotHeight) : species.Hitbox;
        }
    }
}
