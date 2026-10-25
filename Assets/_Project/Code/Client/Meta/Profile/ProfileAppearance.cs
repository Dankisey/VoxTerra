using System;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Meta.Profile
{
    // JsonUtility cannot write the appearance struct, so the profile keeps its fields one by one.
    [Serializable]
    public sealed class ProfileAppearance
    {
        [SerializeField] private byte _raceId;
        [SerializeField] private byte _gender;
        [SerializeField] private byte _hairstyle;
        [SerializeField] private byte _face;
        [SerializeField] private byte _feature;
        [SerializeField] private byte _skinColor;
        [SerializeField] private byte _hairColor;
        [SerializeField] private byte _eyeColor;
        [SerializeField] private byte _clothingColor;

        public ProfileAppearance()
        {
        }

        public ProfileAppearance(AppearanceSet appearance)
        {
            _raceId = appearance.RaceId;
            _gender = appearance.Gender;
            _hairstyle = appearance.Hairstyle;
            _face = appearance.Face;
            _feature = appearance.Feature;
            _skinColor = appearance.SkinColor;
            _hairColor = appearance.HairColor;
            _eyeColor = appearance.EyeColor;
            _clothingColor = appearance.ClothingColor;
        }

        public AppearanceSet ToAppearance()
        {
            return new AppearanceSet(_raceId)
                .WithGender(_gender)
                .WithHairstyle(_hairstyle)
                .WithFace(_face)
                .WithFeature(_feature)
                .WithSkinColor(_skinColor)
                .WithHairColor(_hairColor)
                .WithEyeColor(_eyeColor)
                .WithClothingColor(_clothingColor);
        }
    }
}
