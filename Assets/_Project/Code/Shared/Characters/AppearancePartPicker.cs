namespace _Project.Code.Shared.Characters
{
    public sealed class AppearancePartPicker
    {
        public bool TryPick(AppearanceSet appearance, CharacterPartCatalog catalog, PickedAppearance picked)
        {
            if (catalog.TryGetRace(appearance.RaceId, out CharacterRace race) == false)
                return false;

            bool hasGender = appearance.Gender < race.Genders.Length;
            bool hasColors = appearance.SkinColor < race.SkinColors.Length
                && appearance.HairColor < race.HairColors.Length
                && appearance.EyeColor < race.EyeColors.Length
                && appearance.ClothingColor < catalog.ClothingColors.Length;

            if (hasGender == false || hasColors == false)
                return false;

            CharacterGender gender = race.Genders[appearance.Gender];
            PickBody(race, gender, picked);
            picked.Attachments.Clear();

            if (TryAddBodyAttachments(gender.BodyAttachments, catalog, picked) == false)
                return false;

            bool hasOptions = TryAddAttachment(race.Hairstyles, appearance.Hairstyle, catalog, picked)
                && TryPickFace(gender.Faces, appearance.Face, catalog, picked)
                && TryAddAttachment(gender.Features, appearance.Feature, catalog, picked);

            if (hasOptions == false)
                return false;

            bool hasSwaps = TrySwapParts(race.Hairstyles, appearance.Hairstyle, catalog, picked)
                && TrySwapParts(gender.Faces, appearance.Face, catalog, picked)
                && TrySwapParts(gender.Features, appearance.Feature, catalog, picked);

            if (hasSwaps == false)
                return false;

            picked.SkinColor = race.SkinColors[appearance.SkinColor];
            picked.HairColor = race.HairColors[appearance.HairColor];
            picked.EyeColor = race.EyeColors[appearance.EyeColor];
            picked.ClothingColor = catalog.ClothingColors[appearance.ClothingColor];

            return true;
        }

        private void PickBody(CharacterRace race, CharacterGender gender, PickedAppearance picked)
        {
            picked.MainParts[(int)CharacterSlot.Head] = gender.HeadPart;
            picked.MainParts[(int)CharacterSlot.Torso] = gender.TorsoPart;
            picked.MainParts[(int)CharacterSlot.HandLeft] = race.HandLeftPart;
            picked.MainParts[(int)CharacterSlot.HandRight] = race.HandRightPart;
            picked.MainParts[(int)CharacterSlot.FootLeft] = race.FootLeftPart;
            picked.MainParts[(int)CharacterSlot.FootRight] = race.FootRightPart;
        }

        private bool TryAddBodyAttachments(byte[] parts, CharacterPartCatalog catalog, PickedAppearance picked)
        {
            for (int index = 0; index < parts.Length; index++)
            {
                bool isAttachment = catalog.TryGetPart(parts[index], out CharacterPart part)
                    && part.Slot == CharacterSlot.Attachment;

                if (isAttachment == false)
                    return false;

                picked.Attachments.Add(parts[index]);
            }

            return true;
        }

        private bool TryPickFace(CharacterRaceOption[] options, byte index, CharacterPartCatalog catalog, PickedAppearance picked)
        {
            if (TryGetOptionPart(options, index, out byte id) == false)
                return false;

            if (id == CharacterRaceOption.NO_PART)
                return true;

            if (catalog.TryGetPart(id, out CharacterPart part) == false)
                return false;

            if (part.Slot == CharacterSlot.Head)
                picked.MainParts[(int)CharacterSlot.Head] = id;
            else if (part.Slot == CharacterSlot.Attachment)
                picked.Attachments.Add(id);
            else
                return false;

            return true;
        }

        private bool TryAddAttachment(CharacterRaceOption[] options, byte index, CharacterPartCatalog catalog, PickedAppearance picked)
        {
            if (TryGetOptionPart(options, index, out byte id) == false)
                return false;

            if (id == CharacterRaceOption.NO_PART)
                return true;

            bool isAttachment = catalog.TryGetPart(id, out CharacterPart part)
                && part.Slot == CharacterSlot.Attachment;

            if (isAttachment == false)
                return false;

            picked.Attachments.Add(id);

            return true;
        }

        private bool TrySwapParts(CharacterRaceOption[] options, byte index, CharacterPartCatalog catalog, PickedAppearance picked)
        {
            if (TryGetOption(options, index, out CharacterRaceOption option) == false)
                return false;

            bool isEmptyRow = option == null;

            if (isEmptyRow)
                return true;

            foreach (CharacterPartSwap swap in option.PartSwaps)
            {
                if (TrySwapPart(swap, catalog, picked) == false)
                    return false;
            }

            return true;
        }

        private bool TrySwapPart(CharacterPartSwap swap, CharacterPartCatalog catalog, PickedAppearance picked)
        {
            bool fillsTheSameSlot = catalog.TryGetPart(swap.From, out CharacterPart from)
                && catalog.TryGetPart(swap.To, out CharacterPart to)
                && from.Slot == to.Slot;

            if (fillsTheSameSlot == false)
                return false;

            for (int slot = 0; slot < picked.MainParts.Length; slot++)
            {
                if (picked.MainParts[slot] == swap.From)
                    picked.MainParts[slot] = swap.To;
            }

            for (int index = 0; index < picked.Attachments.Count; index++)
            {
                if (picked.Attachments[index] == swap.From)
                    picked.Attachments[index] = swap.To;
            }

            return true;
        }

        private bool TryGetOptionPart(CharacterRaceOption[] options, byte index, out byte id)
        {
            id = CharacterRaceOption.NO_PART;

            if (TryGetOption(options, index, out CharacterRaceOption option) == false)
                return false;

            bool isEmptyRow = option == null;

            if (isEmptyRow == false)
                id = option.Part;

            return true;
        }

        private bool TryGetOption(CharacterRaceOption[] options, byte index, out CharacterRaceOption option)
        {
            option = null;

            if (options.Length == 0)
                return index == 0;

            if (index >= options.Length)
                return false;

            option = options[index];

            return true;
        }
    }
}
