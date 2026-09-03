using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Готовый набор внешности: по части в каждый основной слот, список навесных и цвета.
    /// </summary>
    /// <remarks>
    /// Пресеты нужны до редактора персонажа: первый из них — внешность по умолчанию,
    /// остальные перебирает отладочная клавиша, чтобы было чем проверить, что два игрока
    /// видят друг друга разными. В вехе M9 их место займёт экран редактора, но сами пресеты
    /// останутся — с них удобно начинать.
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

        /// <summary>Номера частей по основным слотам, в порядке <see cref="CharacterSlot"/>.</summary>
        public byte[] SlotParts => _slotParts;

        /// <summary>Номера навесных частей. Может быть пустым.</summary>
        public byte[] Attachments => _attachments;

        /// <summary>
        /// Цвет тонировки каждого основного слота, в порядке <see cref="CharacterSlot"/>.
        /// </summary>
        /// <remarks>
        /// Навесные части тонировкой не красятся: их цвет задан прямо вокселями. Тонировка
        /// для них появится вместе с редактором персонажа, когда станет понятно, что именно
        /// игрок в них перекрашивает — причёску целиком или отдельные пряди.
        /// </remarks>
        public Color[] SlotTints => _slotTints;
    }
}
