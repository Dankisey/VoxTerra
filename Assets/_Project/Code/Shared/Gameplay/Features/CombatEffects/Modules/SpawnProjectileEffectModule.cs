using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class SpawnProjectileEffectModule : CombatEffectModule<SpawnProjectileCombatEffectData>
    {
        private const byte HASH_TAG = 5;
        private readonly CombatReferenceValidator _combatReferenceValidator;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;

        public SpawnProjectileEffectModule(
            CombatReferenceValidator combatReferenceValidatorDependency,
            ProjectileLaunchCreator projectileLaunchCreatorDependency
        )
        {
            _combatReferenceValidator = combatReferenceValidatorDependency;
            _projectileLaunchCreator = projectileLaunchCreatorDependency;
        }

        public override byte HashTag => HASH_TAG;
        public override CombatEffectRequestKind RequestKind => CombatEffectRequestKind.Batch;

        protected override void Validate(SpawnProjectileCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            _combatReferenceValidator.ValidateReference(effect.Projectile, "projectile", owner, knownIds.Projectiles, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, SpawnProjectileCombatEffectData effect)
        {
            writer.AddDefinition(effect.Projectile);
        }

        protected override void EmitRequest(GameContext game, SpawnProjectileCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            ushort projectileId = default(CombatDefinitionIdReader).IdOf(effect.Projectile);
            game.CreateEntity().AddProjectileSpawnRequest(projectileId, context.SourceNetworkId, context.Origin, context.Direction, context.Potency, context.Tick);
        }

        protected override bool TryGetProjectile(SpawnProjectileCombatEffectData effect, out ProjectileDefinition projectile)
        {
            projectile = effect.Projectile;

            return projectile != null;
        }

        protected override bool TryPredictLaunch(SpawnProjectileCombatEffectData effect, in ProjectilePredictionContext context, out ProjectileLaunch launch)
        {
            launch = default(ProjectileLaunch);

            if (effect.Projectile == null)
                return false;

            return _projectileLaunchCreator.TryOfAction(
                context.World,
                context.Aim,
                context.Targeting,
                effect.Projectile,
                context.Feet,
                context.BodyHeight,
                context.Action.LockedYaw,
                context.Input,
                out launch
            );
        }
    }
}
