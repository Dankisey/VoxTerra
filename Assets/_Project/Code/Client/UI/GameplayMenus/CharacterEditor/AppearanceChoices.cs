using System;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.UI.GameplayMenus.CharacterEditor
{
    // Answers the editor's questions about the catalog: what each row and palette offers for the chosen race.
    public sealed class AppearanceChoices
    {
        private const string RACE_TITLE = "Race";
        private const string GENDER_TITLE = "Gender";
        private const string NOTHING = "None";

        private readonly CharacterPartCatalog _catalog;
        private readonly CharacterGender _noGender = new CharacterGender();

        public AppearanceChoices(CharacterPartCatalog catalog)
        {
            _catalog = catalog;
        }

        public AppearancePalette[] Palettes { get; } =
        {
            AppearancePalette.Skin,
            AppearancePalette.Hair,
            AppearancePalette.Eyes,
            AppearancePalette.Clothing
        };

        public AppearanceRow[] Rows { get; } =
        {
            AppearanceRow.Race,
            AppearanceRow.Gender,
            AppearanceRow.Hairstyle,
            AppearanceRow.Face,
            AppearanceRow.Feature
        };

        private AppearanceRow[] RandomRows { get; } =
        {
            AppearanceRow.Gender,
            AppearanceRow.Hairstyle,
            AppearanceRow.Face,
            AppearanceRow.Feature
        };

        public bool IsShown(AppearanceSet appearance, AppearanceRow row)
        {
            return CountOf(appearance, row) > 0;
        }

        public bool IsShown(AppearanceSet appearance, AppearancePalette palette)
        {
            bool isOptional = palette == AppearancePalette.Clothing || palette == AppearancePalette.Hair;

            if (isOptional == false)
                return true;

            CharacterRace race = RaceOf(appearance);

            if (race == null)
                return false;

            return palette == AppearancePalette.Clothing ? race.HasClothing : race.HasHair;
        }

        public string TitleOf(AppearanceSet appearance, AppearanceRow row)
        {
            CharacterRace race = RaceOf(appearance);

            return row switch
            {
                AppearanceRow.Race => RACE_TITLE,
                AppearanceRow.Gender => GENDER_TITLE,
                AppearanceRow.Hairstyle => race != null ? race.HairstyleTitle : string.Empty,
                AppearanceRow.Face => race != null ? race.FaceTitle : string.Empty,
                _ => race != null ? GenderOf(race, appearance).FeatureTitle : string.Empty
            };
        }

        public string ValueOf(AppearanceSet appearance, AppearanceRow row)
        {
            CharacterRace race = RaceOf(appearance);

            if (race == null)
                return string.Empty;

            return row switch
            {
                AppearanceRow.Race => race.DisplayName,
                AppearanceRow.Gender => NameAt(race.Genders, appearance.Gender, gender => gender.Name),
                AppearanceRow.Hairstyle => NameAt(race.Hairstyles, appearance.Hairstyle, option => option.Name),
                AppearanceRow.Face => NameAt(GenderOf(race, appearance).Faces, appearance.Face, option => option.Name),
                _ => NameAt(GenderOf(race, appearance).Features, appearance.Feature, option => option.Name)
            };
        }

        public AppearanceSet Step(AppearanceSet appearance, AppearanceRow row, int direction)
        {
            int count = CountOf(appearance, row);

            if (count == 0)
                return appearance;

            int next = Wrapped(IndexOf(appearance, row) + direction, count);

            if (row == AppearanceRow.Race)
                return FitToLists(appearance.WithRaceId(_catalog.Races[next].Id));

            return FitToLists(With(appearance, row, (byte)next));
        }

        public ColorRamp[] ColorsOf(AppearanceSet appearance, AppearancePalette palette)
        {
            CharacterRace race = RaceOf(appearance);

            if (race == null)
                return Array.Empty<ColorRamp>();

            return palette switch
            {
                AppearancePalette.Skin => race.SkinColors,
                AppearancePalette.Hair => race.HairColors,
                AppearancePalette.Eyes => race.EyeColors,
                _ => race.ClothingColors
            };
        }

        // The character shader reads ramp colors raw, so in linear color space a swatch shows the color the way it appears on the body.
        public Color SwatchColorOf(ColorRamp ramp)
        {
            bool isLinear = QualitySettings.activeColorSpace == ColorSpace.Linear;

            return isLinear ? ramp.Base.gamma : ramp.Base;
        }

        public int SelectedColorOf(AppearanceSet appearance, AppearancePalette palette)
        {
            return palette switch
            {
                AppearancePalette.Skin => appearance.SkinColor,
                AppearancePalette.Hair => appearance.HairColor,
                AppearancePalette.Eyes => appearance.EyeColor,
                _ => appearance.ClothingColor
            };
        }

        public AppearanceSet WithColor(AppearanceSet appearance, AppearancePalette palette, int index)
        {
            bool isInPalette = index >= 0 && index < ColorsOf(appearance, palette).Length;

            if (isInPalette == false)
                return appearance;

            byte color = (byte)index;

            return palette switch
            {
                AppearancePalette.Skin => appearance.WithSkinColor(color),
                AppearancePalette.Hair => appearance.WithHairColor(color),
                AppearancePalette.Eyes => appearance.WithEyeColor(color),
                _ => appearance.WithClothingColor(color)
            };
        }

        public AppearanceSet Random(System.Random random)
        {
            int raceCount = _catalog.Races.Count;

            if (raceCount == 0)
                return default(AppearanceSet);

            AppearanceSet appearance = new AppearanceSet(_catalog.Races[random.Next(raceCount)].Id);

            foreach (AppearanceRow row in RandomRows)
                appearance = With(appearance, row, (byte)random.Next(Math.Max(CountOf(appearance, row), 1)));

            foreach (AppearancePalette palette in Palettes)
                appearance = WithColor(appearance, palette, random.Next(Math.Max(ColorsOf(appearance, palette).Length, 1)));

            return appearance;
        }

        private CharacterRace RaceOf(AppearanceSet appearance)
        {
            return _catalog.TryGetRace(appearance.RaceId, out CharacterRace race) ? race : null;
        }

        private int CountOf(AppearanceSet appearance, AppearanceRow row)
        {
            CharacterRace race = RaceOf(appearance);

            if (row == AppearanceRow.Race)
                return _catalog.Races.Count;

            if (race == null)
                return 0;

            return row switch
            {
                AppearanceRow.Gender => race.Genders.Length,
                AppearanceRow.Hairstyle => race.Hairstyles.Length,
                AppearanceRow.Face => GenderOf(race, appearance).Faces.Length,
                _ => GenderOf(race, appearance).Features.Length
            };
        }

        private CharacterGender GenderOf(CharacterRace race, AppearanceSet appearance)
        {
            bool hasGender = appearance.Gender < race.Genders.Length;

            return hasGender ? race.Genders[appearance.Gender] : _noGender;
        }

        private int IndexOf(AppearanceSet appearance, AppearanceRow row)
        {
            return row switch
            {
                AppearanceRow.Race => RaceIndexOf(appearance.RaceId),
                AppearanceRow.Gender => appearance.Gender,
                AppearanceRow.Hairstyle => appearance.Hairstyle,
                AppearanceRow.Face => appearance.Face,
                _ => appearance.Feature
            };
        }

        private int RaceIndexOf(byte raceId)
        {
            for (int index = 0; index < _catalog.Races.Count; index++)
            {
                bool isMatch = _catalog.Races[index] != null && _catalog.Races[index].Id == raceId;

                if (isMatch)
                    return index;
            }

            return 0;
        }

        private AppearanceSet With(AppearanceSet appearance, AppearanceRow row, byte index)
        {
            return row switch
            {
                AppearanceRow.Gender => appearance.WithGender(index),
                AppearanceRow.Hairstyle => appearance.WithHairstyle(index),
                AppearanceRow.Face => appearance.WithFace(index),
                AppearanceRow.Feature => appearance.WithFeature(index),
                _ => appearance
            };
        }

        // Another race or gender has other list lengths, so choices past the end start over from the first.
        private AppearanceSet FitToLists(AppearanceSet appearance)
        {
            foreach (AppearanceRow row in RandomRows)
            {
                bool isPastEnd = IndexOf(appearance, row) >= CountOf(appearance, row);

                if (isPastEnd)
                    appearance = With(appearance, row, 0);
            }

            foreach (AppearancePalette palette in Palettes)
            {
                bool isPastEnd = SelectedColorOf(appearance, palette) >= ColorsOf(appearance, palette).Length;

                if (isPastEnd)
                    appearance = WithColor(appearance, palette, 0);
            }

            return appearance;
        }

        private int Wrapped(int index, int count)
        {
            return ((index % count) + count) % count;
        }

        private string NameAt<T>(T[] items, byte index, Func<T, string> nameOf)
        {
            if (items.Length == 0)
                return NOTHING;

            return index < items.Length ? nameOf(items[index]) : NOTHING;
        }
    }
}
