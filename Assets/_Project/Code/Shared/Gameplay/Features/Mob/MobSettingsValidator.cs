using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    public static class MobSettingsValidator
    {
        private const ushort NO_ID = 0;

        public static bool TryValidate(MobSettings settings, CombatCatalogData definitions, List<string> errors)
        {
            int errorCountBefore = errors.Count;

            if (settings == null)
            {
                errors.Add("Mob settings are missing");

                return false;
            }

            HashSet<ushort> ids = new HashSet<ushort>();
            ValidateFactions(settings, errors);
            MobPopulationValidator.ValidateSpawning(settings.Spawning, errors);
            MobAttackSettingsValidator.ValidateAttackMargins(settings, errors);

            foreach (MobSpeciesDefinition species in settings.Species)
                Validate(species, settings, definitions, ids, errors);

            MobPopulationValidator.ValidatePopulation(settings, errors);

            return errors.Count == errorCountBefore;
        }

        private static void ValidateFactions(MobSettings settings, List<string> errors)
        {
            HashSet<MobFaction> factions = new HashSet<MobFaction>();

            foreach (MobFactionSettings faction in settings.Factions)
            {
                if (faction == null || MobFactionRules.IsKnown(faction.Faction) == false)
                {
                    errors.Add("Mob faction is missing or unknown");

                    continue;
                }

                if (factions.Add(faction.Faction) == false)
                    errors.Add("Mob faction " + faction.Faction + ": duplicate settings entry");

                if (MobFactionRules.IsKnownRelation(faction.WithinFactionRelation) == false)
                    errors.Add("Mob faction " + faction.Faction + ": unknown relation within faction");
            }

            if (factions.Contains(MobFaction.Players) == false)
                errors.Add("Shared Players faction is missing");

            HashSet<int> pairs = new HashSet<int>();

            foreach (MobFactionPair pair in settings.FactionRelations)
                ValidateFactionPair(pair, factions, pairs, errors);
        }

        private static void ValidateFactionPair(MobFactionPair pair, HashSet<MobFaction> factions, HashSet<int> pairs, List<string> errors)
        {
            if (pair == null)
            {
                errors.Add("Faction relation is missing");

                return;
            }

            bool haveFactions = factions.Contains(pair.First) && factions.Contains(pair.Second);

            if (haveFactions == false)
                errors.Add("Faction relation references an unknown faction");

            if (pair.First == pair.Second)
                errors.Add("Set the relation within a faction in its settings, separately from pairs");

            int first = (int)pair.First;
            int second = (int)pair.Second;
            const int FACTION_KEY_WIDTH = 256;
            int key = System.Math.Min(first, second) * FACTION_KEY_WIDTH + System.Math.Max(first, second);

            if (pairs.Add(key) == false)
                errors.Add("Duplicate faction pair, including reversed order");

            if (MobFactionRules.IsKnownRelation(pair.Relation) == false)
                errors.Add("Unknown faction relation");
        }

        private static void Validate(MobSpeciesDefinition species, MobSettings settings, CombatCatalogData definitions, HashSet<ushort> ids, List<string> errors)
        {
            if (species == null)
            {
                errors.Add("Creature species is missing");

                return;
            }

            string owner = "Creature species " + species.Id;
            bool hasMobFaction = MobFactionRules.IsKnown(species.Faction)
                && settings.FactionById(species.Faction) != null;

            if (hasMobFaction == false)
                errors.Add(owner + ": mob faction is unknown or missing from settings");

            if (species.Id == NO_ID)
                errors.Add(owner + ": ID zero is reserved for no species");
            else if (ids.Add(species.Id) == false)
                errors.Add(owner + ": duplicate ID");

            ValidateBody(species, owner, errors);
            ValidateHitbox(species, owner, errors);
            MobNavigationSettingsValidator.ValidateFlight(species, owner, errors);
            MobAttackSettingsValidator.ValidatePack(species, owner, errors);
            bool hasValidPersonalSpace = species.PersonalSpaceRadius >= 0f && species.PersonalSpaceRadius < float.PositiveInfinity;

            if (hasValidPersonalSpace == false)
                errors.Add(owner + ": personal space radius must be nonnegative and finite");

            if (species.PathSettings == null)
                errors.Add(owner + ": path settings are missing; the creature cannot find a route");
            else
                MobNavigationSettingsValidator.ValidatePathLimits(species.ToPathAgent(), owner, errors);

            MobBehaviourValidator.Validate(species.Behaviour, owner, errors);
            MobAttackSettingsValidator.ValidateBehaviourStatuses(species.Behaviour, definitions, owner, errors);

            MobAttackSettingsValidator.ValidateAttacks(species, definitions, owner, errors);
        }

        private static void ValidateBody(MobSpeciesDefinition species, string owner, List<string> errors)
        {
            bool hasValidBody = IsPositiveFinite(species.Radius) && IsPositiveFinite(species.Height);

            if (hasValidBody == false)
                errors.Add(owner + ": body radius and height must be positive and finite");
        }

        private static void ValidateHitbox(MobSpeciesDefinition species, string owner, List<string> errors)
        {
            BodyHitbox hitbox = species.Hitbox;
            bool isHeadOff = hitbox.Head.Size.Equals(float3.zero);

            if (IsValidBox(hitbox.Torso) == false)
                errors.Add(owner + ": torso box must have a finite center and positive dimensions");

            if (isHeadOff == false && IsValidBox(hitbox.Head) == false)
                errors.Add(owner + ": head box must have a finite center and positive dimensions or zero size");
        }

        private static bool IsValidBox(BodyBox box)
        {
            bool hasFiniteCenter = math.all(math.isfinite(box.Center));
            bool hasPositiveSize = IsPositiveFinite(box.Size.x) && IsPositiveFinite(box.Size.y) && IsPositiveFinite(box.Size.z);

            return hasFiniteCenter && hasPositiveSize;
        }

        internal static bool IsPositiveFinite(float value)
        {
            return value > 0f && value < float.PositiveInfinity;
        }
    }
}
