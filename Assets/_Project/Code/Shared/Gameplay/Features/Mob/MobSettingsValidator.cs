using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.Navigation;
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
            ValidateSpawning(settings.Spawning, errors);
            ValidateAttackMargins(settings, errors);

            foreach (MobSpeciesDefinition species in settings.Species)
                Validate(species, settings, definitions, ids, errors);

            ValidatePopulation(settings, errors);

            return errors.Count == errorCountBefore;
        }

        private static void ValidatePopulation(MobSettings settings, List<string> errors)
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

        // A smaller cancel margin would cancel attacks started at the reach boundary.
        private static void ValidateAttackMargins(MobSettings settings, List<string> errors)
        {
            bool areFinite = math.isfinite(settings.AttackStartMargin) && math.isfinite(settings.AttackCancelMargin);
            bool isOrdered = settings.AttackStartMargin >= 0f && settings.AttackCancelMargin >= settings.AttackStartMargin;

            if (areFinite == false || isOrdered == false)
                errors.Add("Mob attacks: reach margins must be finite and nonnegative; cancel margin must be at least start margin");
        }

        private static void ValidateSpawning(MobSpawnSettings spawning, List<string> errors)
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

            bool hasValidDistances = IsPositiveFinite(spawning.MobSpacing)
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

        private static bool IsInFiniteRange(float value, float minimum, float maximum)
        {
            return math.isfinite(value) && value >= minimum && value <= maximum;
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
            ValidateFlight(species, owner, errors);
            ValidatePack(species, owner, errors);
            bool hasValidPersonalSpace = species.PersonalSpaceRadius >= 0f && species.PersonalSpaceRadius < float.PositiveInfinity;

            if (hasValidPersonalSpace == false)
                errors.Add(owner + ": personal space radius must be nonnegative and finite");

            if (species.PathSettings == null)
                errors.Add(owner + ": path settings are missing; the creature cannot find a route");
            else
                ValidatePathLimits(species.ToPathAgent(), owner, errors);

            MobBehaviourValidator.Validate(species.Behaviour, owner, errors);
            ValidateBehaviourStatuses(species.Behaviour, definitions, owner, errors);

            ValidateAttacks(species, definitions, owner, errors);
        }

        private static void ValidateAttacks(MobSpeciesDefinition species, CombatCatalogData definitions, string owner, List<string> errors)
        {
            bool hasValidCooldownShare = math.isfinite(species.LaterPhaseCooldownShare)
                && species.LaterPhaseCooldownShare >= 0f && species.LaterPhaseCooldownShare <= 1f;

            if (hasValidCooldownShare == false)
                errors.Add(owner + ": late phase cooldown share must be finite and from 0 to 1");

            if (species.Attacks.Count == 0)
            {
                errors.Add(owner + ": attack table is empty");

                return;
            }

            if (species.Attacks.Count > MobSpeciesDefinition.MAX_ATTACKS)
                errors.Add(owner + ": attack table exceeds " + MobSpeciesDefinition.MAX_ATTACKS + " rows");

            for (int index = 0; index < species.Attacks.Count; index++)
            {
                MobAttackOption option = species.Attacks[index];
                string row = owner + ": attack " + index;

                if (option?.Action == null)
                {
                    errors.Add(row + " is missing");

                    continue;
                }

                bool isAttackKnown = definitions != null && definitions.ActionById(option.Action.Id) == option.Action;

                if (isAttackKnown == false)
                    errors.Add(row + " (" + option.Action.Id + ") is missing from the combat catalog");

                CombatActionDefinition followUp = option.Action.HitFollowUp;
                bool isFollowUpKnown = followUp == null || (definitions != null && definitions.ActionById(followUp.Id) == followUp);

                if (isFollowUpKnown == false)
                    errors.Add(row + ": hit reply action (" + followUp.Id + ") is missing from the combat catalog");

                bool hasValidBand = IsPositiveFinite(option.MaxDistance) && option.MinDistance <= option.MaxDistance;

                if (hasValidBand == false)
                    errors.Add(row + ": distance must be finite with start no greater than end");

                if (option.Weight < 1 || option.CooldownTicks < 0)
                    errors.Add(row + ": weight must be at least 1 and cooldown at least 0");

                if (option.HasMaxCombatPhase && option.MinCombatPhase > option.MaxCombatPhase)
                    errors.Add(row + ": first combat phase must not exceed last");

                bool hasReachVolume = StrikeVolumeFinder.FindTargetVolume(option.Action) != null;

                if (option.IsReachChecked && hasReachVolume == false)
                    errors.Add(row + ": cannot check reach; action has no target search volume");

                bool hasValidLead = math.isfinite(option.LeadShare) && option.LeadShare >= 0f && option.LeadShare <= 1f
                    && option.MaxLeadTicks >= 0;

                if (hasValidLead == false)
                    errors.Add(row + ": lead share must be from 0 to 1 and tick limit at least 0");
            }

            ValidatePhaseActions(species, owner, errors);
        }

        private static void ValidatePhaseActions(MobSpeciesDefinition species, string owner, List<string> errors)
        {
            if (species.Behaviour == null)
                return;

            foreach (MobStateData state in species.Behaviour.States)
            {
                if (state?.Activity is StartCombatPhaseActivityData phase)
                {
                    bool hasRow = false;

                    foreach (MobAttackOption row in species.Attacks)
                    {
                        bool isPhaseAction = phase.Action != null && row?.Action == phase.Action;

                        if (isPhaseAction == false)
                            continue;

                        hasRow = true;

                        if (row.FitsCombatPhase(phase.Phase) == false)
                            errors.Add(owner + ", state '" + state.Name + "': transition action is unavailable in the target combat phase");
                    }

                    if (hasRow == false)
                        errors.Add(owner + ", state '" + state.Name + "': phase transition action is missing from the attack table");

                    if (phase.Phase == 0)
                        errors.Add(owner + ", state '" + state.Name + "': transition must lead to a phase after the initial phase");
                }
            }
        }

        private static void ValidateBehaviourStatuses(MobBehaviourDefinition behaviour, CombatCatalogData definitions, string owner, List<string> errors)
        {
            if (behaviour == null)
                return;

            foreach (MobStateData state in behaviour.States)
            {
                StatusDefinition status = state?.Activity?.UsedStatus;

                if (status == null)
                    continue;

                bool isKnown = definitions != null && definitions.StatusById(status.Id) == status;

                if (isKnown == false)
                    errors.Add(owner + ", state '" + state.Name + "': status " + status.Id + " is missing from the combat catalog");
            }
        }

        private static void ValidatePack(MobSpeciesDefinition species, string owner, List<string> errors)
        {
            if (species.PackAttackLimit < 1 || species.PackTurnCost < 1 || species.AttackTurnTicks < 1)
                errors.Add(owner + ": queue size, slot cost and approach time must be positive");

            bool hasValidDistances = IsPositiveFinite(species.AttackWaitDistance)
                && IsPositiveFinite(species.AttackApproachDistance)
                && species.AttackApproachDistance > species.AttackWaitDistance;

            if (hasValidDistances == false)
                errors.Add(owner + ": approach distance must exceed positive waiting distance");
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

        private static void ValidateFlight(MobSpeciesDefinition species, string owner, List<string> errors)
        {
            bool isKnownLocomotion = species.Locomotion == MobLocomotion.Ground || species.Locomotion == MobLocomotion.Flying;

            if (isKnownLocomotion == false)
                errors.Add(owner + ": unknown movement mode");

            if (species.IsFlying == false)
                return;

            if (IsPositiveFinite(species.HoverHeight) == false)
                errors.Add(owner + ": flight spawn height must be positive and finite");

            if (IsPositiveFinite(species.VerticalSpeed) == false)
                errors.Add(owner + ": vertical flight speed must be positive and finite");

            if (IsPositiveFinite(species.VerticalAcceleration) == false)
                errors.Add(owner + ": vertical flight acceleration must be positive and finite");

            FlightNavigationSettings flight = species.FlightNavigation;
            bool hasSurfaceLimits = flight.SurfaceRiseBlocks > 0 && flight.SurfaceDropBlocks > 0 && flight.SurfaceSearchDepth > 0;

            if (hasSurfaceLimits == false)
                errors.Add(owner + ": flight surface search limits must be positive");

            bool hasClearance = IsPositiveFinite(flight.GroundClearance) && flight.GroundClearance <= species.HoverHeight;

            if (hasClearance == false)
                errors.Add(owner + ": flight clearance must be positive and no greater than hover height");

            bool hasLocalRadius = IsPositiveFinite(flight.LocalRadius) && flight.LocalRadius >= 1f;

            if (hasLocalRadius == false)
                errors.Add(owner + ": near flight radius must be finite and at least one block");

            bool hasHeightOffset = math.isfinite(flight.GoalHeightOffset);
            bool hasTolerance = IsPositiveFinite(flight.LevelTolerance) && flight.LevelTolerance <= flight.GroundClearance;

            if (hasHeightOffset == false || hasTolerance == false)
                errors.Add(owner + ": target height must be finite; tolerance must be positive and no greater than flight clearance");
        }

        private static void ValidatePathLimits(PathAgent agent, string owner, List<string> errors)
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

        private static bool IsPositiveFinite(float value)
        {
            return value > 0f && value < float.PositiveInfinity;
        }
    }
}
