using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    internal static class MobPopulationValidator
    {
        public static void ValidateSpawning(MobSpawnSettings spawning, List<string> errors)
        {
            if (spawning == null)
            {
                errors.Add("Mob spawning settings are missing");

                return;
            }

            bool hasValidChances = IsInFiniteRange(spawning.CampChance, 0f, 1f)
                && IsInFiniteRange(spawning.WandererChance, 0f, 1f);

            if (hasValidChances == false)
                errors.Add("Mob spawning: probabilities must be finite and from 0 to 1");

            bool hasValidDistances = MobSettingsValidator.IsPositiveFinite(spawning.MobSpacing)
                && IsInFiniteRange(spawning.MinWandererDistance, 0f, float.MaxValue);

            if (hasValidDistances == false)
                errors.Add("Mob spawning: placement step must be positive and minimum distance nonnegative; both must be finite");

            if (IsInFiniteRange(spawning.ViewAngleDegrees, 0f, 360f) == false)
                errors.Add("Mob spawning: view angle must be finite and from 0 to 360 degrees");

            bool hasValidTicks = spawning.RespawnTicks >= 1 && spawning.CheckIntervalTicks >= 1;

            if (hasValidTicks == false)
                errors.Add("Mob spawning: recovery and check periods must be positive integer ticks");

            if (spawning.MaxSpawnsPerCheck < 1)
                errors.Add("Mob spawning: spawn budget per check must be positive");
        }

        public static void ValidatePopulation(MobSettings settings, List<string> errors)
        {
            MobSpawnSettings spawning = settings.Spawning;

            if (spawning == null)
                return;

            foreach (MobCampDefinition camp in spawning.Camps)
            {
                if (camp == null)
                    errors.Add("Mob spawning: null reference in camp list");
                else
                    ValidateCamp(camp, settings, errors);
            }

            ValidateChances(spawning.Wanderers, "Wanderers", settings, errors);

            if (settings.DebugGoblinSpecies != null && IsListed(settings.DebugGoblinSpecies, settings) == false)
                errors.Add("Mob debug: goblin " + settings.DebugGoblinSpecies.name + " is not in the species list");

            if (settings.DebugLargeSpecies != null && IsListed(settings.DebugLargeSpecies, settings) == false)
                errors.Add("Mob debug: large species " + settings.DebugLargeSpecies.name + " is not in the species list");

            if (settings.DebugCamp != null)
                ValidateCamp(settings.DebugCamp, settings, errors);
        }

        private static void ValidateCamp(MobCampDefinition camp, MobSettings settings, List<string> errors)
        {
            string owner = "Camp " + camp.name;

            if (camp.Weight < 0 || camp.AttackBudget < 1)
                errors.Add(owner + ": weight must be nonnegative and queue budget positive");

            int maxCount = camp.CanHaveLeader ? 1 : 0;

            foreach (MobCampGroup group in camp.Groups)
            {
                if (group == null)
                {
                    errors.Add(owner + ": null roster row");

                    continue;
                }

                bool hasValidCount = group.MinCount >= 0 && group.MaxCount >= group.MinCount;

                if (hasValidCount == false)
                    errors.Add(owner + ": row slot count bounds must increase from 0");

                maxCount += group.MaxCount;
                ValidateChances(group.Species, owner, settings, errors);
                bool canFillPlaces = group.MaxCount == 0 || MobSpeciesChance.TotalWeightOf(group.Species) > 0;

                if (canFillPlaces == false)
                    errors.Add(owner + ": row has slots but no species with positive weight");
            }

            if (maxCount < 1 || maxCount > ushort.MaxValue)
                errors.Add(owner + ": camp must have from 1 to " + ushort.MaxValue + " slots");

            if (camp.Leader != null && IsListed(camp.Leader, settings) == false)
                errors.Add(owner + ": leader " + camp.Leader.name + " is not in the species list");

            if (IsInFiniteRange(camp.LeaderChance, 0f, 1f) == false)
                errors.Add(owner + ": leader chance must be finite and from 0 to 1");
        }

        private static void ValidateChances(IReadOnlyList<MobSpeciesChance> chances, string owner, MobSettings settings, List<string> errors)
        {
            foreach (MobSpeciesChance chance in chances)
            {
                if (chance == null || chance.Species == null)
                {
                    errors.Add(owner + ": species row has no species");

                    continue;
                }

                if (chance.Weight < 0)
                    errors.Add(owner + ": weight of species " + chance.Species.name + " is negative");

                if (IsListed(chance.Species, settings) == false)
                    errors.Add(owner + ": species " + chance.Species.name + " is not in the species list");
            }
        }

        private static bool IsListed(MobSpeciesDefinition species, MobSettings settings)
        {
            foreach (MobSpeciesDefinition listed in settings.Species)
            {
                if (listed == species)
                    return true;
            }

            return false;
        }

        private static bool IsInFiniteRange(float value, float minimum, float maximum)
        {
            return math.isfinite(value) && value >= minimum && value <= maximum;
        }
    }
}
