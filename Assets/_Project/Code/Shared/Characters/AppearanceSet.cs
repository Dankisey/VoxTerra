using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    public unsafe partial struct AppearanceSet
    {
        private const int GREEN_SHIFT = 8;
        private const int BLUE_SHIFT = 16;
        private const int ALPHA_SHIFT = 24;
        private const uint CHANNEL_MASK = 0xFF;
        private const uint NO_PACKED_TINT = 0u;
        private const byte NO_PART = 0;

        private fixed byte _mainParts[CharacterCatalogLimits.MAIN_SLOT_COUNT];
        private fixed uint _mainTints[CharacterCatalogLimits.MAIN_SLOT_COUNT];
        private fixed byte _attachments[CharacterCatalogLimits.MAX_ATTACHMENTS];

        private byte _attachmentCount;

        public AppearanceSet(CharacterPreset preset) : this()
        {
            if (preset == null)
                return;

            int partCount = Mathf.Min(preset.SlotParts.Length, CharacterCatalogLimits.MAIN_SLOT_COUNT);

            for (int slot = 0; slot < partCount; slot++)
                SetMainPart(slot, preset.SlotParts[slot]);

            int tintCount = Mathf.Min(preset.SlotTints.Length, CharacterCatalogLimits.MAIN_SLOT_COUNT);

            for (int slot = 0; slot < tintCount; slot++)
                SetMainTint(slot, preset.SlotTints[slot]);

            int attachmentCount = Mathf.Min(preset.Attachments.Length, CharacterCatalogLimits.MAX_ATTACHMENTS);

            for (int index = 0; index < attachmentCount; index++)
                TryAddAttachment(preset.Attachments[index]);
        }

        private readonly Color32 UntintedColor => new Color32(255, 255, 255, 255);
        public readonly int AttachmentCount => _attachmentCount;

        public readonly byte MainPart(int slot)
        {
            if (IsMainSlot(slot) == false)
                return NO_PART;

            return _mainParts[slot];
        }

        public void SetMainPart(int slot, byte id)
        {
            if (IsMainSlot(slot) == false)
                return;

            _mainParts[slot] = id;
        }

        public readonly Color32 MainTint(int slot)
        {
            if (IsMainSlot(slot) == false)
                return UntintedColor;

            return Unpack(_mainTints[slot]);
        }

        public void SetMainTint(int slot, Color32 tint)
        {
            if (IsMainSlot(slot) == false)
                return;

            _mainTints[slot] = Pack(tint);
        }

        public readonly byte Attachment(int index)
        {
            bool isInList = index >= 0 && index < _attachmentCount;

            if (isInList == false)
                return NO_PART;

            return _attachments[index];
        }

        public bool TryAddAttachment(byte id)
        {
            if (_attachmentCount >= CharacterCatalogLimits.MAX_ATTACHMENTS)
                return false;

            _attachments[_attachmentCount] = id;
            _attachmentCount++;

            return true;
        }

        public void ClearAttachments()
        {
            _attachmentCount = 0;
        }

        public readonly uint PackedTint(int slot)
        {
            if (IsMainSlot(slot) == false)
                return NO_PACKED_TINT;

            return _mainTints[slot];
        }

        public void SetPackedTint(int slot, uint packed)
        {
            if (IsMainSlot(slot) == false)
                return;

            _mainTints[slot] = packed;
        }

        public readonly bool SameAs(AppearanceSet other)
        {
            if (_attachmentCount != other._attachmentCount)
                return false;

            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
            {
                if (_mainParts[slot] != other._mainParts[slot])
                    return false;

                if (_mainTints[slot] != other._mainTints[slot])
                    return false;
            }

            for (int index = 0; index < _attachmentCount; index++)
            {
                if (_attachments[index] != other._attachments[index])
                    return false;
            }

            return true;
        }

        public readonly bool HasAllMainParts()
        {
            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
            {
                if (_mainParts[slot] == NO_PART)
                    return false;
            }

            return true;
        }

        private readonly bool IsMainSlot(int slot)
        {
            return slot >= 0 && slot < CharacterCatalogLimits.MAIN_SLOT_COUNT;
        }

        private readonly uint Pack(Color32 color)
        {
            return color.r
                | ((uint)color.g << GREEN_SHIFT)
                | ((uint)color.b << BLUE_SHIFT)
                | ((uint)color.a << ALPHA_SHIFT);
        }

        private readonly Color32 Unpack(uint packed)
        {
            byte red = (byte)(packed & CHANNEL_MASK);
            byte green = (byte)((packed >> GREEN_SHIFT) & CHANNEL_MASK);
            byte blue = (byte)((packed >> BLUE_SHIFT) & CHANNEL_MASK);
            byte alpha = (byte)((packed >> ALPHA_SHIFT) & CHANNEL_MASK);

            return new Color32(red, green, blue, alpha);
        }
    }
}
