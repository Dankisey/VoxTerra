using System.Collections.Generic;
using _Project.Code.Shared.Navigation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    internal static class MobNavigationSettingsValidator
    {
        public static void ValidateFlight(MobSpeciesDefinition species, string owner, List<string> errors)
        {
            bool isKnownLocomotion = species.Locomotion == MobLocomotion.Ground || species.Locomotion == MobLocomotion.Flying;

            if (isKnownLocomotion == false)
                errors.Add(owner + ": unknown movement mode");

            if (species.IsFlying == false)
                return;

            if (MobSettingsValidator.IsPositiveFinite(species.HoverHeight) == false)
                errors.Add(owner + ": flight spawn height must be positive and finite");

            if (MobSettingsValidator.IsPositiveFinite(species.VerticalSpeed) == false)
                errors.Add(owner + ": vertical flight speed must be positive and finite");

            if (MobSettingsValidator.IsPositiveFinite(species.VerticalAcceleration) == false)
                errors.Add(owner + ": vertical flight acceleration must be positive and finite");

            FlightNavigationSettings flight = species.FlightNavigation;
            bool hasSurfaceLimits = flight.SurfaceRiseBlocks > 0 && flight.SurfaceDropBlocks > 0 && flight.SurfaceSearchDepth > 0;

            if (hasSurfaceLimits == false)
                errors.Add(owner + ": flight surface search limits must be positive");

            bool hasClearance = MobSettingsValidator.IsPositiveFinite(flight.GroundClearance) && flight.GroundClearance <= species.HoverHeight;

            if (hasClearance == false)
                errors.Add(owner + ": flight clearance must be positive and no greater than hover height");

            bool hasLocalRadius = MobSettingsValidator.IsPositiveFinite(flight.LocalRadius) && flight.LocalRadius >= 1f;

            if (hasLocalRadius == false)
                errors.Add(owner + ": near flight radius must be finite and at least one block");

            bool hasHeightOffset = math.isfinite(flight.GoalHeightOffset);
            bool hasTolerance = MobSettingsValidator.IsPositiveFinite(flight.LevelTolerance) && flight.LevelTolerance <= flight.GroundClearance;

            if (hasHeightOffset == false || hasTolerance == false)
                errors.Add(owner + ": target height must be finite; tolerance must be positive and no greater than flight clearance");
        }

        public static void ValidatePathLimits(PathAgent agent, string owner, List<string> errors)
        {
            if (agent.StepBlocks < 1 || agent.FallBlocks < 1)
                errors.Add(owner + ": step-up and drop must be at least one block; the connectivity graph assumes all can traverse them");

            if (agent.FallBlocks > PathGraphLimits.MAX_FALL)
                errors.Add(owner + ": the graph does not support drops deeper than " + PathGraphLimits.MAX_FALL + " blocks");

            if (agent.JumpBlocks > PathGraphLimits.MAX_JUMP)
                errors.Add(owner + ": the graph does not support jumps longer than " + PathGraphLimits.MAX_JUMP + " blocks");

            if (math.max(agent.HighestRise, agent.ClimbBlocks) > PathGraphLimits.MAX_RISE)
                errors.Add(owner + ": the graph does not support climbs higher than " + PathGraphLimits.MAX_RISE + " blocks");

            if (agent.Width > PathGraphLimits.MAX_WIDTH || PathGraphLimits.HeightBlocksOf(agent) > PathGraphLimits.MAX_HEIGHT)
                errors.Add(owner + ": the graph does not check bodies larger than " + PathGraphLimits.MAX_WIDTH + "×" + PathGraphLimits.MAX_HEIGHT + " blocks");
        }
    }
}
