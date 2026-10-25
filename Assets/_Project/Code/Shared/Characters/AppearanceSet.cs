namespace _Project.Code.Shared.Characters
{
    // Field order is the network layout of the replicated component.
    public partial struct AppearanceSet
    {
        private const byte NO_RACE = 0;

        private byte _raceId;
        private byte _gender;
        private byte _hairstyle;
        private byte _face;
        private byte _feature;
        private byte _skinColor;
        private byte _hairColor;
        private byte _eyeColor;
        private byte _clothingColor;

        public AppearanceSet(byte raceId) : this()
        {
            _raceId = raceId;
        }

        public readonly byte RaceId => _raceId;
        public readonly byte Gender => _gender;
        public readonly byte Hairstyle => _hairstyle;
        public readonly byte Face => _face;
        public readonly byte Feature => _feature;
        public readonly byte SkinColor => _skinColor;
        public readonly byte HairColor => _hairColor;
        public readonly byte EyeColor => _eyeColor;
        public readonly byte ClothingColor => _clothingColor;
        public readonly bool HasRace => _raceId != NO_RACE;

        public readonly AppearanceSet WithRaceId(byte raceId)
        {
            AppearanceSet changed = this;
            changed._raceId = raceId;

            return changed;
        }

        public readonly AppearanceSet WithGender(byte gender)
        {
            AppearanceSet changed = this;
            changed._gender = gender;

            return changed;
        }

        public readonly AppearanceSet WithHairstyle(byte hairstyle)
        {
            AppearanceSet changed = this;
            changed._hairstyle = hairstyle;

            return changed;
        }

        public readonly AppearanceSet WithFace(byte face)
        {
            AppearanceSet changed = this;
            changed._face = face;

            return changed;
        }

        public readonly AppearanceSet WithFeature(byte feature)
        {
            AppearanceSet changed = this;
            changed._feature = feature;

            return changed;
        }

        public readonly AppearanceSet WithSkinColor(byte skinColor)
        {
            AppearanceSet changed = this;
            changed._skinColor = skinColor;

            return changed;
        }

        public readonly AppearanceSet WithHairColor(byte hairColor)
        {
            AppearanceSet changed = this;
            changed._hairColor = hairColor;

            return changed;
        }

        public readonly AppearanceSet WithEyeColor(byte eyeColor)
        {
            AppearanceSet changed = this;
            changed._eyeColor = eyeColor;

            return changed;
        }

        public readonly AppearanceSet WithClothingColor(byte clothingColor)
        {
            AppearanceSet changed = this;
            changed._clothingColor = clothingColor;

            return changed;
        }

        public readonly bool SameAs(AppearanceSet other)
        {
            return _raceId == other._raceId
                && _gender == other._gender
                && _hairstyle == other._hairstyle
                && _face == other._face
                && _feature == other._feature
                && _skinColor == other._skinColor
                && _hairColor == other._hairColor
                && _eyeColor == other._eyeColor
                && _clothingColor == other._clothingColor;
        }
    }
}
