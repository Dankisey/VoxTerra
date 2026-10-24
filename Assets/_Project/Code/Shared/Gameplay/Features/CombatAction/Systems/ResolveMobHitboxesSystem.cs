using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Systems
{
    public sealed class ResolveMobHitboxesSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly MobSettings _settings;
        private readonly CombatCatalogData _definitions;
        private readonly CharacterCapabilityRules _characterCapabilityRules;

        public ResolveMobHitboxesSystem(Contexts contexts, MobSettings settings, CombatCatalog catalog,
            CharacterCapabilityRules characterCapabilityRulesDependency
        )
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.MobSpeciesId).NoneOf(GameMatcher.ClientMirror))
        {
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _game = contexts.game;
            _settings = settings;
            _definitions = catalog.Definitions;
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

        private BodyHitbox HitboxOf(GameEntity mob, MobSpeciesDefinition species)
        {
            bool hasAction = mob.hasCombatActionState && mob.combatActionState.Value.ActionId != (ushort)CombatActionId.None;

            if (hasAction)
                return ActionHitboxOf(mob.combatActionState.Value, species);

            bool isStaggered = mob.hasCombatActionState && _characterCapabilityRules.IsStaggered(mob.combatActionState.Value);

            if (isStaggered && species.HasStaggerHitbox)
                return species.StaggerHitbox;

            bool isLying = mob.isSwimming && species.SwimmingHitboxPivotHeight > 0f;

            return isLying ? species.Hitbox.TippedForward(species.SwimmingHitboxPivotHeight) : species.Hitbox;
        }

        private BodyHitbox ActionHitboxOf(CombatActionState action, MobSpeciesDefinition species)
        {
            CombatActionDefinition definition = _definitions.ActionById(action.DefinitionId);
            bool hasPhaseHitboxes = definition != null && definition.PhaseHitboxes.Count > 0;

            if (hasPhaseHitboxes == false)
                return species.Hitbox;

            bool hasStartedPhase = (uint)_game.simulationTick.Value >= action.PhaseStartedAtTick;

            if (hasStartedPhase == false)
                return species.Hitbox;

            if (definition.TryGetPhaseHitbox((CombatActionPhase)action.PhaseIndex, out ActionPhaseHitbox boxes) == false)
                return species.Hitbox;

            return species.Hitbox.WithBoxes(boxes.Torso, boxes.Head);
        }
    }
}
