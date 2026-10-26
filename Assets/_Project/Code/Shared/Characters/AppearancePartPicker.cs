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

            bool hasOptions = TryAddOption(race.Hairstyles, appearance.Hairstyle, picked)
                && TryAddOption(gender.Faces, appearance.Face, picked)
                && TryAddOption(gender.Features, appearance.Feature, picked);

            if (hasOptions == false)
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

        // An empty option list hides its editor row, so only index zero is valid there.
        private bool TryAddOption(CharacterRaceOption[] options, byte index, PickedAppearance picked)
        {
            if (options.Length == 0)
                return index == 0;

            if (index >= options.Length)
                return false;

            byte part = options[index].Part;

            if (part != CharacterRaceOption.NO_PART)
                picked.Attachments.Add(part);

            return true;
        }
    }
}
