using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    [CreateAssetMenu(fileName = "CharacterPartCatalog", menuName = "VoxTerra/Character Part Catalog")]
    public sealed class CharacterPartCatalog : ScriptableObject
    {
        [Tooltip("Every body part a character may be built from.")]
        [SerializeField] private List<CharacterPart> _parts = new List<CharacterPart>();

        [Tooltip("Playable races. A new player starts the editor with the first one.")]
        [SerializeField] private List<CharacterRace> _races = new List<CharacterRace>();

        [Tooltip("Clothing color ramps, shared by all races. They also color underwear, sandal straps, and hair ties.")]
        [SerializeField] private ColorRamp[] _clothingColors = new ColorRamp[0];

        public IReadOnlyList<CharacterPart> Parts => _parts;
        public IReadOnlyList<CharacterRace> Races => _races;
        public ColorRamp[] ClothingColors => _clothingColors;

        public AppearanceSet DefaultAppearance
        {
            get
            {
                bool hasRace = _races.Count > 0 && _races[0] != null;

                return hasRace ? new AppearanceSet(_races[0].Id) : default(AppearanceSet);
            }
        }

        public bool TryGetPart(byte id, out CharacterPart part)
        {
            for (int index = 0; index < _parts.Count; index++)
            {
                if (_parts[index].Id != id)
                    continue;

                part = _parts[index];

                return true;
            }

            part = null;

            return false;
        }

        public bool TryGetRace(byte id, out CharacterRace race)
        {
            for (int index = 0; index < _races.Count; index++)
            {
                bool isMatch = _races[index] != null && _races[index].Id == id;

                if (isMatch == false)
                    continue;

                race = _races[index];

                return true;
            }

            race = null;

            return false;
        }

        public void ApplyForAuthoring(List<CharacterPart> parts, List<CharacterRace> races, ColorRamp[] clothingColors)
        {
            _parts = parts;
            _races = races;
            _clothingColors = clothingColors;
        }
    }
}
