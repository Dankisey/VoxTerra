using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class ChargedShotEffectModule : CombatEffectModule<ChargedShotCombatEffectData>
    {
        private const byte HASH_TAG = 16;
        private readonly ChargedShots _chargedShots;
        private readonly CombatReferenceValidator _combatReferenceValidator;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;

        public ChargedShotEffectModule(
            ChargedShots chargedShotsDependency,
            CombatReferenceValidator combatReferenceValidatorDependency,
            ProjectileLaunchCreator projectileLaunchCreatorDependency
        )
        {
            _chargedShots = chargedShotsDependency;
            _combatReferenceValidator = combatReferenceValidatorDependency;
            _projectileLaunchCreator = projectileLaunchCreatorDependency;
        }

        public override byte HashTag => HASH_TAG;
        public override CombatEffectRequestKind RequestKind => CombatEffectRequestKind.ChargedShot;

        protected override void Validate(ChargedShotCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            if (isChargedAction == false)
            {
                errors.Add(owner + ": charged shot " + index + " is only valid in a charged action instruction");

                return;
            }

            bool hasInvalidCurves = effect.MinSpeed < 0f
                || effect.MaxSpeed < effect.MinSpeed
                || effect.MinDamageMultiplier < 0f
                || effect.MaxDamageMultiplier < effect.MinDamageMultiplier;

            if (hasInvalidCurves)
                errors.Add(owner + ": invalid speed or damage curves for charged shot " + index);
            _combatReferenceValidator.ValidateReference(effect.Projectile, "projectile", owner, knownIds.Projectiles, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, ChargedShotCombatEffectData effect)
        {
            writer.AddDefinition(effect.Projectile);
            writer.AddFloat(effect.MinSpeed);
            writer.AddFloat(effect.MaxSpeed);
            writer.AddFloat(effect.MinDamageMultiplier);
            writer.AddFloat(effect.MaxDamageMultiplier);
        }

        protected override void EmitRequest(GameContext game, ChargedShotCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            throw new System.InvalidOperationException("Charged shots are emitted by LaunchChargedShotsSystem.");
        }

        protected override bool TryGetProjectile(ChargedShotCombatEffectData effect, out ProjectileDefinition projectile)
        {
            projectile = effect.Projectile;

            return projectile != null;
        }

        protected override bool TryPredictLaunch(ChargedShotCombatEffectData effect, in ProjectilePredictionContext context, out ProjectileLaunch launch)
        {
            launch = default(ProjectileLaunch);

            if (effect.Projectile == null)
                return false;

            float charge = _chargedShots.ChargeAtRelease(context.Definition, context.Action);
            launch = _projectileLaunchCreator.OfChargedShot(
                context.World,
                context.Aim,
                effect,
                charge,
                context.Feet,
                context.BodyHeight,
                context.Input
            );

            return true;
        }
    }
}
