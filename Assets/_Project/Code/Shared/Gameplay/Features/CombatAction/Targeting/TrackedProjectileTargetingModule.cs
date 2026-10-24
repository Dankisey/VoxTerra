using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting
{
    public sealed class TrackedProjectileTargetingModule : CombatTargetingModule<TrackedProjectileCombatTargetingData>
    {
        private const byte HASH_TAG = 9;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;

        public TrackedProjectileTargetingModule(LivingEntityFinder livingEntityFinderDependency, ProjectileLaunchPoint projectileLaunchPointDependency)
        {
            _livingEntityFinder = livingEntityFinderDependency;
            _projectileLaunchPoint = projectileLaunchPointDependency;
        }

        public override byte HashTag => HASH_TAG;

        protected override void Validate(TrackedProjectileCombatTargetingData targeting, string owner, List<string> errors)
        {
            bool hasValidLead = targeting.Projectile != null && targeting.LeadShare >= 0f
                && targeting.LeadShare <= 1f && targeting.MaxLeadTicks >= 0;

            if (hasValidLead == false)
                errors.Add(owner + ": lead projectile is missing or its share/duration is invalid");

            bool hasValidBodyAim = targeting.HeadAimChance >= 0f && targeting.HeadAimChance <= 1f
                && targeting.AimOffsetShare >= 0f && targeting.AimOffsetShare <= 1f;

            if (hasValidBodyAim == false)
                errors.Add(owner + ": headshot chance and aim shift share must be from 0 to 1");
        }

        protected override void ValidateInstruction(TrackedProjectileCombatTargetingData targeting, ActionInstructionData instruction, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            ushort projectileId = default(CombatDefinitionIdReader).IdOf(targeting.Projectile);
            bool hasMatchingEffect = false;

            foreach (CombatEffectData effect in instruction.Effects)
            {
                bool matches = effect is SpawnProjectileCombatEffectData spawn && spawn.Projectile == targeting.Projectile;

                if (matches)
                    hasMatchingEffect = true;
            }

            bool matchesCatalog = knownIds.Projectiles.TryGetValue(projectileId, out CombatDefinition known) && known == targeting.Projectile;
            bool hasInvalidProjectile = matchesCatalog == false || hasMatchingEffect == false;

            if (hasInvalidProjectile)
                errors.Add(owner + ": lead must use the same catalog projectile as the instruction");
        }

        protected override void WriteFields(CombatContentHashWriter writer, TrackedProjectileCombatTargetingData targeting)
        {
            writer.AddDefinition(targeting.Projectile);
            writer.AddFloat(targeting.LeadShare);
            writer.AddInt(targeting.MaxLeadTicks);
            writer.AddFloat(targeting.HeadAimChance);
            writer.AddFloat(targeting.AimOffsetShare);
        }

        protected override void Resolve(TrackedProjectileCombatTargetingData targeting, in ActionFiring firing, CombatTargetingContext context, List<GameEntity> candidates, ref AbilityTargetBuffer targets)
        {
            GameEntity target = _livingEntityFinder.Find(context.Game, firing.ClaimedTargetNetworkId);
            bool hasAim = target != null && firing.Source.hasMobAimPoint;
            targets.Direction = float3.zero;

            if (hasAim)
            {
                targets.Point = firing.Source.mobAimPoint.Value;
                float height = firing.Source.hasCapsuleShape ? firing.Source.capsuleShape.Height : 0f;
                float3 launchPoint = _projectileLaunchPoint.AtChestOf(firing.SourceFeet, height);
                targets.Direction = math.normalizesafe(targets.Point - launchPoint);
            }
        }
    }
}
