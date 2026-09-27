using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Все части тела, которые бывают у персонажей, и готовые наборы внешности.
    /// </summary>
    /// <remarks>
    /// Лежит в <c>Shared</c>, потому что читают оба: клиент собирает персонажа, сервер проверяет
    /// запрос смены внешности. Меши попадут и в headless-билд — это дешевле двух каталогов,
    /// которые однажды разъедутся номерами. Поиск перебором: частей десятки, а не тысячи.
    /// </remarks>
    [CreateAssetMenu(fileName = "CharacterPartCatalog", menuName = "CubePG/Character Part Catalog")]
    public sealed class CharacterPartCatalog : ScriptableObject
    {
        [Tooltip("Every body part a character may be built from.")]
        [SerializeField] private List<CharacterPart> _parts = new List<CharacterPart>();

        [Tooltip("Ready made combinations of parts and colours. The first one is what a new player gets.")]
        [SerializeField] private List<CharacterPreset> _presets = new List<CharacterPreset>();

        public IReadOnlyList<CharacterPart> Parts => _parts;

        public IReadOnlyList<CharacterPreset> Presets => _presets;

        /// <summary>Внешность игрока без сохранения — первый пресет каталога.</summary>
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

        /// <summary>Пресет по кругу — для отладочной клавиши смены внешности.</summary>
        public CharacterPreset PresetAt(int index)
        {
            int presetCount = _presets.Count;

            if (presetCount == 0)
                return null;

            int wrappedIndex = ((index % presetCount) + presetCount) % presetCount;

            return _presets[wrappedIndex];
        }
    }
}
