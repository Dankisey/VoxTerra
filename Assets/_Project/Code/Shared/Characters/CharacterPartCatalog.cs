using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    [CreateAssetMenu(fileName = "CharacterPartCatalog", menuName = "VoxTerra/Character Part Catalog")]
    public sealed class CharacterPartCatalog : ScriptableObject
    {
        [Tooltip("Every body part a character may be built from.")]
        [SerializeField] private List<CharacterPart> _parts = new List<CharacterPart>();

        [Tooltip("Ready made combinations of parts and colours. The first one is what a new player gets.")]
        [SerializeField] private List<CharacterPreset> _presets = new List<CharacterPreset>();

        public IReadOnlyList<CharacterPart> Parts => _parts;

        public IReadOnlyList<CharacterPreset> Presets => _presets;

        public CharacterPreset DefaultPreset => _presets.Count > 0 ? _presets[0] : null;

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

        public CharacterPreset PresetAtWrappedIndex(int index)
        {
            int presetCount = _presets.Count;

            if (presetCount == 0)
                return null;

            int wrappedIndex = ((index % presetCount) + presetCount) % presetCount;

            return _presets[wrappedIndex];
        }
    }
}
