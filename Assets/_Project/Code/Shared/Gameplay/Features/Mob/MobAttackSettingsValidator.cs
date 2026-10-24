using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    public sealed class MobAttackSettingsValidator
    {
        private readonly MobPopulationValidator _mobPopulationValidator;
        private readonly StrikeVolumeFinder _strikeVolumeFinder;

        public MobAttackSettingsValidator(MobPopulationValidator mobPopulationValidatorDependency, StrikeVolumeFinder strikeVolumeFinderDependency)
        {
            _mobPopulationValidator = mobPopulationValidatorDependency;
            _strikeVolumeFinder = strikeVolumeFinderDependency;
        }

        // A smaller cancel margin would cancel attacks started at the reach boundary.
        public void ValidateAttackMargins(MobSettings settings, List<string> errors)
        {
            bool areFinite = math.isfinite(settings.AttackStartMargin) && math.isfinite(settings.AttackCancelMargin);
            bool isOrdered = settings.AttackStartMargin >= 0f && settings.AttackCancelMargin >= settings.AttackStartMargin;

            if (areFinite == false || isOrdered == false)
                errors.Add("Mob attacks: reach margins must be finite and nonnegative; cancel margin must be at least start margin");
        }

        public void ValidateAttacks(MobSpeciesDefinition species, CombatCatalogData definitions, string owner, List<string> errors)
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

                bool hasValidBand = _mobPopulationValidator.IsPositiveFinite(option.MaxDistance) && option.MinDistance <= option.MaxDistance;

                if (hasValidBand == false)
                    errors.Add(row + ": distance must be finite with start no greater than end");

                if (option.Weight < 1 || option.CooldownTicks < 0)
                    errors.Add(row + ": weight must be at least 1 and cooldown at least 0");

                if (option.HasMaxCombatPhase && option.MinCombatPhase > option.MaxCombatPhase)
                    errors.Add(row + ": first combat phase must not exceed last");

                bool hasReachVolume = _strikeVolumeFinder.FindFirstTargetVolume(option.Action) != null;

                if (option.IsReachChecked && hasReachVolume == false)
                    errors.Add(row + ": cannot check reach; action has no target search volume");

                bool hasValidLead = math.isfinite(option.LeadShare) && option.LeadShare >= 0f && option.LeadShare <= 1f
                    && option.MaxLeadTicks >= 0;

                if (hasValidLead == false)
                    errors.Add(row + ": lead share must be from 0 to 1 and tick limit at least 0");
            }

            ValidatePhaseActions(species, owner, errors);
        }

        public void ValidateBehaviourStatuses(MobBehaviourDefinition behaviour, CombatCatalogData definitions, string owner, List<string> errors)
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

        public void ValidatePack(MobSpeciesDefinition species, string owner, List<string> errors)
        {
            if (species.PackAttackLimit < 1 || species.PackTurnCost < 1 || species.AttackTurnTicks < 1)
                errors.Add(owner + ": queue size, slot cost and approach time must be positive");

            bool hasValidDistances = _mobPopulationValidator.IsPositiveFinite(species.AttackWaitDistance)
                && _mobPopulationValidator.IsPositiveFinite(species.AttackApproachDistance)
                && species.AttackApproachDistance > species.AttackWaitDistance;

            if (hasValidDistances == false)
                errors.Add(owner + ": approach distance must exceed positive waiting distance");
        }

        private void ValidatePhaseActions(MobSpeciesDefinition species, string owner, List<string> errors)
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
    }
}
