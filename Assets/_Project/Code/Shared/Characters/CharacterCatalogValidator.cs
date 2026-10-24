using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    public static class CharacterCatalogValidator
    {
        private const float WIDTH_TOLERANCE = 0.0001f;
        private const byte NO_PART = 0;
        private const string APPEARANCE_TITLE = "Appearance";

        public static bool IsWidthValid(Mesh mesh)
        {
            if (mesh == null)
                return false;

            Vector3 size = mesh.bounds.size;
            float allowedWidth = CharacterCatalogLimits.MAX_PART_WIDTH + WIDTH_TOLERANCE;

            return size.x <= allowedWidth && size.z <= allowedWidth;
        }

        public static bool TryValidateParts(IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            int countBefore = errors.Count;
            HashSet<byte> seenIds = new HashSet<byte>();

            for (int index = 0; index < parts.Count; index++)
                ValidatePart(parts[index], seenIds, errors);

            return errors.Count == countBefore;
        }

        public static bool TryValidatePreset(CharacterPreset preset, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            int countBefore = errors.Count;
            string title = "Preset " + preset.Name;

            if (preset.SlotParts.Length != CharacterCatalogLimits.MAIN_SLOT_COUNT)
                errors.Add(title + ": required slot count is " + CharacterCatalogLimits.MAIN_SLOT_COUNT);

            if (preset.SlotTints.Length != CharacterCatalogLimits.MAIN_SLOT_COUNT)
                errors.Add(title + ": required color count is " + CharacterCatalogLimits.MAIN_SLOT_COUNT);

            int slotCount = Mathf.Min(preset.SlotParts.Length, CharacterCatalogLimits.MAIN_SLOT_COUNT);

            for (int slot = 0; slot < slotCount; slot++)
                ValidateMainPart(title, preset.SlotParts[slot], (CharacterSlot)slot, parts, errors);

            if (preset.Attachments.Length > CharacterCatalogLimits.MAX_ATTACHMENTS)
                errors.Add(title + ": attachment count exceeds " + CharacterCatalogLimits.MAX_ATTACHMENTS);

            for (int index = 0; index < preset.Attachments.Length; index++)
                ValidateAttachment(title, preset.Attachments[index], parts, errors);

            return errors.Count == countBefore;
        }

        public static bool TryValidateAppearance(AppearanceSet set, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            int countBefore = errors.Count;

            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
                ValidateMainPart(APPEARANCE_TITLE, set.MainPart(slot), (CharacterSlot)slot, parts, errors);

            if (set.AttachmentCount > CharacterCatalogLimits.MAX_ATTACHMENTS)
                errors.Add(APPEARANCE_TITLE + ": attachment count exceeds " + CharacterCatalogLimits.MAX_ATTACHMENTS);

            for (int index = 0; index < set.AttachmentCount; index++)
                ValidateAttachment(APPEARANCE_TITLE, set.Attachment(index), parts, errors);

            return errors.Count == countBefore;
        }

        private static void ValidatePart(CharacterPart part, HashSet<byte> seenIds, List<string> errors)
        {
            string title = "Part " + part.Name;

            if (part.Id == NO_PART)
                errors.Add(title + ": zero is reserved for no part");

            if (seenIds.Add(part.Id) == false)
                errors.Add(title + ": ID " + part.Id + " is already used");

            bool isWidthLimited = part.Slot != CharacterSlot.Attachment;

            if (part.Mesh == null)
                errors.Add(title + ": mesh is missing");
            else if (isWidthLimited && IsWidthValid(part.Mesh) == false)
                errors.Add(title + ": wider than " + CharacterCatalogLimits.MAX_PART_WIDTH + " m");
        }

        private static void ValidateMainPart(
            string title,
            byte id,
            CharacterSlot slot,
            IReadOnlyList<CharacterPart> parts,
            List<string> errors
        )
        {
            if (TryFindPart(parts, id, out CharacterPart part) == false)
            {
                errors.Add(title + ": part with ID " + id + " is missing from the catalog (slot " + slot + ")");

                return;
            }

            if (part.Slot != slot)
                errors.Add(title + ": part " + part.Name + " is in the wrong slot");
        }

        private static void ValidateAttachment(string title, byte id, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            if (TryFindPart(parts, id, out CharacterPart part) == false)
            {
                errors.Add(title + ": attachment with ID " + id + " is missing from the catalog");

                return;
            }

            if (part.Slot != CharacterSlot.Attachment)
                errors.Add(title + ": part " + part.Name + " is not an attachment");
        }

        private static bool TryFindPart(IReadOnlyList<CharacterPart> parts, byte id, out CharacterPart found)
        {
            for (int index = 0; index < parts.Count; index++)
            {
                if (parts[index].Id != id)
                    continue;

                found = parts[index];

                return true;
            }

            found = null;

            return false;
        }
    }
}
