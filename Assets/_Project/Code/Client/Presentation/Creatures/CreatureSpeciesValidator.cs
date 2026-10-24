using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Creatures
{
    public sealed class CreatureSpeciesValidator
    {
        private const float NO_PREVIOUS_SPEED = -1f;
        private const float PHASE_START = 0f;
        private const float PHASE_END = 1f;
        private const int BIPED_LEG_COUNT = 2;
        private readonly CreatureLegLayout _creatureLegLayout;
        private readonly CreatureRigValidator _creatureRigValidator;
        private readonly CreatureWingFinder _creatureWingFinder;

        public CreatureSpeciesValidator(
            CreatureLegLayout creatureLegLayoutDependency,
            CreatureRigValidator creatureRigValidatorDependency,
            CreatureWingFinder creatureWingFinderDependency
        )
        {
            _creatureLegLayout = creatureLegLayoutDependency;
            _creatureRigValidator = creatureRigValidatorDependency;
            _creatureWingFinder = creatureWingFinderDependency;
        }

        public bool TryValidate(CreatureSpecies species, List<string> errors)
        {
            if (species == null)
            {
                errors.Add("Creature species: null reference");

                return false;
            }

            int errorCountBefore = errors.Count;
            string title = "Species " + species.SpeciesName;
            bool hasLegSettings = species.Animation != null && species.Animation.Legs != null;

            if (species.Model == null)
                errors.Add(title + ": rig model is missing");

            if (hasLegSettings == false)
                errors.Add(title + ": leg settings are missing");

            if (species.Rig == null)
            {
                errors.Add(title + ": rig definition is missing");

                return false;
            }

            _creatureRigValidator.TryValidateRig(species.Rig, errors);

            if (species.Model != null)
                _creatureRigValidator.TryValidateModel(species.Rig, species.Model.transform, title, errors);

            ValidateParts(species, title, errors);
            ValidateGaits(species, title, errors);
            ValidateWings(species, title, errors);

            return errors.Count == errorCountBefore;
        }

        private void ValidateParts(CreatureSpecies species, string title, List<string> errors)
        {
            int fittedTorsos = 0;

            foreach (CreaturePart part in species.Parts)
            {
                string partTitle = title + ", part " + part.Name;

                if (part.Mesh == null)
                    errors.Add(partTitle + ": mesh is missing");

                if (species.Rig.HasSlot(part.Bone) == false)
                    errors.Add(partTitle + ": bone " + part.Bone + " is missing from the rig");

                if (part.Binding == CreaturePartBinding.FittedHumanoidTorso)
                {
                    fittedTorsos++;
                    bool hasTorsoBones = part.Bone == CreatureBone.Hips && species.Rig.HasSlot(CreatureBone.UpperChest);

                    if (hasTorsoBones == false)
                        errors.Add(partTitle + ": a single humanoid torso requires Hips and UpperChest");

                    bool hasBoneOffset = part.Offset != UnityEngine.Vector3.zero || part.Rotation != UnityEngine.Vector3.zero;

                    if (hasBoneOffset)
                        errors.Add(partTitle + ": a single torso must attach to Hips without bone offset or rotation");
                }
                else if (part.Binding != CreaturePartBinding.Bone)
                    errors.Add(partTitle + ": unknown part attachment");
            }

            if (fittedTorsos > 1)
                errors.Add(title + ": exactly one humanoid torso is required");
        }

        private void ValidateWings(CreatureSpecies species, string title, List<string> errors)
        {
            bool hasWingLimbs = _creatureWingFinder.WingsOf(species.Rig).Count > 0;
            bool hasWingSettings = species.Wings != null;

            if (hasWingLimbs && hasWingSettings == false)
                errors.Add(title + ": rig has wings but no flap settings");

            if (hasWingSettings && hasWingLimbs == false)
                errors.Add(title + ": flap settings are present but rig has no wings");
        }

        private void ValidateGaits(CreatureSpecies species, string title, List<string> errors)
        {
            int legCount = _creatureLegLayout.LegsOf(species.Rig).Count;
            bool hasGaits = species.Gaits != null && species.Gaits.Count > 0;

            if (hasGaits == false)
            {
                errors.Add(title + ": no gaits");

                return;
            }

            float previousSpeed = NO_PREVIOUS_SPEED;

            for (int index = 0; index < species.Gaits.Count; index++)
            {
                Gait gait = species.Gaits[index];

                ValidateGait(gait, legCount, previousSpeed, title + ", gait " + gait.Name, errors);
                previousSpeed = gait.MinSpeed;
            }
        }

        private void ValidateGait(Gait gait, int legCount, float previousSpeed, string gaitTitle, List<string> errors)
        {
            int phaseCount = gait.Phases.Count;
            bool areAllLegsInAir = gait.MaxLegsInAir >= legCount && legCount > BIPED_LEG_COUNT;

            if (phaseCount != legCount)
                errors.Add(gaitTitle + ": phase count is " + phaseCount + ", but leg count is " + legCount);

            if (areAllLegsInAir)
                errors.Add(gaitTitle + ": all legs may be airborne at once");

            if (gait.MinSpeed <= previousSpeed)
                errors.Add(gaitTitle + ": speed thresholds must increase from slow to fast");

            for (int leg = 0; leg < phaseCount; leg++)
            {
                float phase = gait.Phases[leg];
                bool isOutsideCycle = phase < PHASE_START || phase >= PHASE_END;

                if (isOutsideCycle)
                    errors.Add(gaitTitle + ": leg phase " + leg + " is outside [0, 1)");
            }
        }
    }
}
