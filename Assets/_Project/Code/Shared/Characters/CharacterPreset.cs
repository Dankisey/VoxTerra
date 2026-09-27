using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Готовый набор внешности: по части в каждый основной слот, навесные части и цвета.
    /// </summary>
    /// <remarks>
    /// Первый пресет — внешность по умолчанию, остальные перебирает отладочная клавиша, чтобы
    /// проверить, что два игрока видят друг друга разными. Редактор персонажа (M9) их не отменит:
    /// с них удобно начинать.
    /// </remarks>
    [Serializable]
    public sealed class CharacterPreset
    {
        [Tooltip("Name for the inspector. Does not affect the game.")]
        [SerializeField] private string _name;

        [Tooltip("Part chosen for each main slot, in slot order.")]
        [SerializeField] private byte[] _slotParts = new byte[CharacterCatalogLimits.MAIN_SLOT_COUNT];

        [Tooltip("Extra parts worn on top of the main slots.")]
        [SerializeField] private byte[] _attachments = Array.Empty<byte>();

        [Tooltip("Colour applied to each main slot, in slot order.")]
        [SerializeField] private Color[] _slotTints = new Color[CharacterCatalogLimits.MAIN_SLOT_COUNT];

        public CharacterPreset()
        {
        }

        public CharacterPreset(string name, byte[] slotParts, byte[] attachments, Color[] slotTints)
        {
            _name = name;
            _slotParts = slotParts;
            _attachments = attachments;
            _slotTints = slotTints;
        }

        public string Name => _name;

        /// <summary>Номера частей в порядке <see cref="CharacterSlot"/>.</summary>
        public byte[] SlotParts => _slotParts;

        public byte[] Attachments => _attachments;

        /// <summary>Тонировка основных слотов в порядке <see cref="CharacterSlot"/>.</summary>
        /// <remarks>
        /// Навесные части не тонируются — их цвет задан вокселями. Тонировка для них появится
        /// с редактором персонажа, когда станет ясно, что именно игрок в них перекрашивает.
        /// </remarks>
        public Color[] SlotTints => _slotTints;
    }
}
