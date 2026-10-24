using System.Collections.Generic;

namespace _Project.Code.Shared.Characters
{
    public static class CreatureRigValidator
    {
        private const byte NO_RIG = 0;
        private const int LEGS_PER_PAIR = 2;

        public static bool TryValidateRig(CreatureRigDefinition rig, List<string> errors)
        {
            int countBefore = errors.Count;

            if (rig == null)
            {
                errors.Add("Rig: null catalog reference");

                return false;
            }

            string title = "Rig " + rig.RigName;

            if (rig.Id == NO_RIG)
                errors.Add(title + ": zero is reserved for no rig");

            ValidateSlots(rig, title, errors);

            if (rig.HasSlot(rig.RootBone) == false)
                errors.Add(title + ": root bone " + rig.RootBone + " is missing from the slots");

            ValidateLimbBones(rig, title, errors);
            ValidateLegPairs(rig, title, errors);

            return errors.Count == countBefore;
        }

        public static bool TryValidateCatalog(IReadOnlyList<CreatureRigDefinition> rigs, List<string> errors)
        {
            int countBefore = errors.Count;
            HashSet<byte> seenIds = new HashSet<byte>();

            for (int index = 0; index < rigs.Count; index++)
            {
                CreatureRigDefinition rig = rigs[index];

                TryValidateRig(rig, errors);

                if (rig == null)
                    continue;

                if (seenIds.Add(rig.Id) == false)
                    errors.Add("Rig " + rig.RigName + ": ID " + rig.Id + " is already used");
            }

            return errors.Count == countBefore;
        }

        private static void ValidateSlots(CreatureRigDefinition rig, string title, List<string> errors)
        {
            HashSet<CreatureBone> seenSlots = new HashSet<CreatureBone>();
            HashSet<string> seenBoneNames = new HashSet<string>();

            for (int index = 0; index < rig.Slots.Count; index++)
            {
                CreatureRigSlot slot = rig.Slots[index];

                if (slot.Slot == CreatureBone.None)
                    errors.Add(title + ": empty slot in bone list");
                else if (seenSlots.Add(slot.Slot) == false)
                    errors.Add(title + ": slot " + slot.Slot + " is used twice");

                if (string.IsNullOrEmpty(slot.BoneName))
                    errors.Add(title + ": slot " + slot.Slot + " has no bone name");
                else if (seenBoneNames.Add(slot.BoneName) == false)
                    errors.Add(title + ": bone " + slot.BoneName + " is used in two slots");
            }
        }

        private static void ValidateLimbBones(CreatureRigDefinition rig, string title, List<string> errors)
        {
            for (int index = 0; index < rig.Limbs.Count; index++)
            {
                CreatureLimb limb = rig.Limbs[index];
                string limbTitle = title + ", limb " + limb.Name;
                bool hasBones = limb.Bones != null && limb.Bones.Length > 0;

                if (hasBones == false)
                {
                    errors.Add(limbTitle + ": no bones");

                    continue;
                }

                foreach (CreatureBone bone in limb.Bones)
                {
                    if (rig.HasSlot(bone) == false)
                        errors.Add(limbTitle + ": bone " + bone + " is missing from the slots");
                }
            }
        }

        private static void ValidateLegPairs(CreatureRigDefinition rig, string title, List<string> errors)
        {
            int legCount = 0;

            for (int index = 0; index < rig.Limbs.Count; index++)
            {
                CreatureLimb limb = rig.Limbs[index];

                if (limb.Kind != CreatureLimbKind.Leg)
                    continue;

                bool isFirstOfPair = legCount % LEGS_PER_PAIR == 0;
                CreatureBodySide expectedSide = isFirstOfPair ? CreatureBodySide.Left : CreatureBodySide.Right;

                if (limb.Side != expectedSide)
                    errors.Add(title + ", leg " + limb.Name + ": legs must form left-right pairs; found side " + limb.Side);

                legCount++;
            }

            bool hasUnpairedLeg = legCount % LEGS_PER_PAIR != 0;

            if (hasUnpairedLeg)
                errors.Add(title + ": leg count is " + legCount + ", but the stepper requires pairs");
        }
    }
}
