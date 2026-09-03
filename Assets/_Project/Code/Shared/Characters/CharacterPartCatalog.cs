using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Все части тела, которые бывают у персонажей, и готовые наборы внешности.
    /// </summary>
    /// <remarks>
    /// Каталог лежит в <c>Shared</c>, а не в клиенте, потому что читают его оба: клиент —
    /// чтобы собрать персонажа, сервер — чтобы проверить запрос смены внешности (существует
    /// ли такая часть, не превышен ли предел навесных). Ссылки на меши при этом попадут
    /// и в headless-билд; это дешевле, чем два каталога, которые однажды разъедутся номерами.
    ///
    /// Поиск по номеру — обычный перебор. Частей тут десятки, а не тысячи, и словарь
    /// пришлось бы держать в согласии с правками в инспекторе.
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

        /// <summary>Внешность, которую получает игрок без сохранения. Это первый пресет каталога.</summary>
        public CharacterPreset DefaultPreset => _presets.Count > 0 ? _presets[0] : null;

        public bool TryGetPart(byte id, out CharacterPart part)
        {
            for (int i = 0; i < _parts.Count; i++)
            {
                if (_parts[i].Id != id)
                    continue;

                part = _parts[i];

                return true;
            }

            part = null;

            return false;
        }

        /// <summary>Пресет по кругу: нужен отладочной клавише смены внешности.</summary>
        public CharacterPreset PresetAt(int index)
        {
            if (_presets.Count == 0)
                return null;

            int wrapped = ((index % _presets.Count) + _presets.Count) % _presets.Count;

            return _presets[wrapped];
        }
    }
}
