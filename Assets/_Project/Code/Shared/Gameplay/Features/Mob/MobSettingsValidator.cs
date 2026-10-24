using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    public sealed class MobSettingsValidator
    {
        private const ushort NO_ID = 0;
        private readonly MobAttackSettingsValidator _mobAttackSettingsValidator;
        private readonly MobBehaviourValidator _mobBehaviourValidator;
        private readonly MobFactionRules _mobFactionRules;
        private readonly MobNavigationSettingsValidator _mobNavigationSettingsValidator;
        private readonly MobPopulationValidator _mobPopulationValidator;

        public MobSettingsValidator(
            MobAttackSettingsValidator mobAttackSettingsValidatorDependency,
            MobBehaviourValidator mobBehaviourValidatorDependency,
            MobFactionRules mobFactionRulesDependency,
            MobNavigationSettingsValidator mobNavigationSettingsValidatorDependency,
            MobPopulationValidator mobPopulationValidatorDependency
        )
        {
            _mobAttackSettingsValidator = mobAttackSettingsValidatorDependency;
            _mobBehaviourValidator = mobBehaviourValidatorDependency;
            _mobFactionRules = mobFactionRulesDependency;
            _mobNavigationSettingsValidator = mobNavigationSettingsValidatorDependency;
            _mobPopulationValidator = mobPopulationValidatorDependency;
        }

        public bool TryValidate(MobSettings settings, CombatCatalogData definitions, List<string> errors)
        {
            int errorCountBefore = errors.Count;

            if (settings == null)
            {
                errors.Add("Mob settings are missing");

                return false;
            }

            HashSet<ushort> ids = new HashSet<ushort>();
            ValidateFactions(settings, errors);
            _mobPopulationValidator.ValidateSpawning(settings.Spawning, errors);
            _mobAttackSettingsValidator.ValidateAttackMargins(settings, errors);

            foreach (MobSpeciesDefinition species in settings.Species)
                Validate(species, settings, definitions, ids, errors);
            _mobPopulationValidator.ValidatePopulation(settings, errors);

            return errors.Count == errorCountBefore;
        }

        private void ValidateFactions(MobSettings settings, List<string> errors)
        {
            HashSet<MobFaction> factions = new HashSet<MobFaction>();

            foreach (MobFactionSettings faction in settings.Factions)
            {
                if (faction == null || _mobFactionRules.IsKnown(faction.Faction) == false)
                {
                    errors.Add("Mob faction is missing or unknown");

                    continue;
                }

                if (factions.Add(faction.Faction) == false)
                    errors.Add("Mob faction " + faction.Faction + ": duplicate settings entry");

                if (_mobFactionRules.IsKnownRelation(faction.WithinFactionRelation) == false)
                    errors.Add("Mob faction " + faction.Faction + ": unknown relation within faction");
            }

            if (factions.Contains(MobFaction.Players) == false)
                errors.Add("Shared Players faction is missing");

            HashSet<int> pairs = new HashSet<int>();

            foreach (MobFactionPair pair in settings.FactionRelations)
                ValidateFactionPair(pair, factions, pairs, errors);
        }

        private void ValidateFactionPair(MobFactionPair pair, HashSet<MobFaction> factions, HashSet<int> pairs, List<string> errors)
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

            if (_mobFactionRules.IsKnownRelation(pair.Relation) == false)
                errors.Add("Unknown faction relation");
        }

        private void Validate(MobSpeciesDefinition species, MobSettings settings, CombatCatalogData definitions, HashSet<ushort> ids, List<string> errors)
        {
            if (species == null)
            {
                errors.Add("Creature species is missing");

                return;
            }

            string owner = "Creature species " + species.Id;
            bool hasMobFaction = _mobFactionRules.IsKnown(species.Faction)
                && settings.FactionById(species.Faction) != null;

            if (hasMobFaction == false)
                errors.Add(owner + ": mob faction is unknown or missing from settings");

            if (species.Id == NO_ID)
                errors.Add(owner + ": ID zero is reserved for no species");
            else if (ids.Add(species.Id) == false)
                errors.Add(owner + ": duplicate ID");

            ValidateBody(species, owner, errors);
            ValidateHitbox(species, owner, errors);
            _mobNavigationSettingsValidator.ValidateFlight(species, owner, errors);
            _mobAttackSettingsValidator.ValidatePack(species, owner, errors);
            bool hasValidPersonalSpace = species.PersonalSpaceRadius >= 0f && species.PersonalSpaceRadius < float.PositiveInfinity;

            if (hasValidPersonalSpace == false)
                errors.Add(owner + ": personal space radius must be nonnegative and finite");

            if (species.PathSettings == null)
                errors.Add(owner + ": path settings are missing; the creature cannot find a route");
            else
                _mobNavigationSettingsValidator.ValidatePathLimits(species.ToPathAgent(), owner, errors);
            _mobBehaviourValidator.Validate(species.Behaviour, owner, errors);
            _mobAttackSettingsValidator.ValidateBehaviourStatuses(species.Behaviour, definitions, owner, errors);
            _mobAttackSettingsValidator.ValidateAttacks(species, definitions, owner, errors);
        }

        private void ValidateBody(MobSpeciesDefinition species, string owner, List<string> errors)
        {
            bool hasValidBody = _mobPopulationValidator.IsPositiveFinite(species.Radius) && _mobPopulationValidator.IsPositiveFinite(species.Height);

            if (hasValidBody == false)
                errors.Add(owner + ": body radius and height must be positive and finite");
        }

        private void ValidateHitbox(MobSpeciesDefinition species, string owner, List<string> errors)
        {
            BodyHitbox hitbox = species.Hitbox;
            bool isHeadOff = hitbox.Head.Size.Equals(float3.zero);

            if (IsValidBox(hitbox.Torso) == false)
                errors.Add(owner + ": torso box must have a finite center and positive dimensions");

            if (isHeadOff == false && IsValidBox(hitbox.Head) == false)
                errors.Add(owner + ": head box must have a finite center and positive dimensions or zero size");
        }

        private bool IsValidBox(BodyBox box)
        {
            bool hasFiniteCenter = math.all(math.isfinite(box.Center));
            bool hasPositiveSize = _mobPopulationValidator.IsPositiveFinite(box.Size.x) && _mobPopulationValidator.IsPositiveFinite(box.Size.y) && _mobPopulationValidator.IsPositiveFinite(box.Size.z);

            return hasFiniteCenter && hasPositiveSize;
        }
    }
    }
