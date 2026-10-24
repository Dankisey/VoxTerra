using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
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

        public byte[] SlotParts => _slotParts;

        public byte[] Attachments => _attachments;

        public Color[] SlotTints => _slotTints;
    }
}
