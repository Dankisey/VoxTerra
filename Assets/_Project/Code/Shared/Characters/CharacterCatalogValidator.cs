using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Проверяет каталог частей: номера, меши, габариты, пресеты и присланные наборы внешности.
    /// Функции чистые и ничего не логируют — их зовут и тесты, и сервер.
    /// </summary>
    /// <remarks>
    /// Часть шире коробки столкновений не падает и не мигает: персонаж просто задевает стены
    /// плечом там, где по симуляции проходит. Поэтому ловить её надо до сборки.
    ///
    /// Навесных частей это не касается: волосы и шляпы не физичны и могут выходить за силуэт,
    /// как в Cube World и Trove, — решение пользователя от 2026-09-29.
    /// </remarks>
    public static class CharacterCatalogValidator
    {
        private const float WIDTH_TOLERANCE = 0.0001f;
        private const byte NO_PART = 0;
        private const string APPEARANCE_TITLE = "Внешность";

        /// <remarks>
        /// Только по X и Z. По высоте предела нет: шляпа обязана быть выше головы,
        /// а коробка столкновений от неё не зависит.
        /// </remarks>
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

        /// <summary>Пресет ссылается на существующие части и заполняет все основные слоты.</summary>
        public static bool TryValidatePreset(CharacterPreset preset, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            int countBefore = errors.Count;
            string title = "Пресет " + preset.Name;

            if (preset.SlotParts.Length != CharacterCatalogLimits.MAIN_SLOT_COUNT)
                errors.Add(title + ": слотов должно быть " + CharacterCatalogLimits.MAIN_SLOT_COUNT);

            if (preset.SlotTints.Length != CharacterCatalogLimits.MAIN_SLOT_COUNT)
                errors.Add(title + ": цветов должно быть " + CharacterCatalogLimits.MAIN_SLOT_COUNT);

            int slotCount = Mathf.Min(preset.SlotParts.Length, CharacterCatalogLimits.MAIN_SLOT_COUNT);

            for (int slot = 0; slot < slotCount; slot++)
                ValidateMainPart(title, preset.SlotParts[slot], (CharacterSlot)slot, parts, errors);

            if (preset.Attachments.Length > CharacterCatalogLimits.MAX_ATTACHMENTS)
                errors.Add(title + ": навесных частей больше " + CharacterCatalogLimits.MAX_ATTACHMENTS);

            for (int index = 0; index < preset.Attachments.Length; index++)
                ValidateAttachment(title, preset.Attachments[index], parts, errors);

            return errors.Count == countBefore;
        }

        /// <summary>
        /// Проверяет набор внешности, пришедший от клиента: все ли части существуют и стоят
        /// ли они в своих слотах.
        /// </summary>
        /// <remarks>
        /// Недоверчивая: номер части в намерении клиента может быть любым байтом. Предел
        /// навесных частей переступить сейчас нечем — набор больше не вмещает, — но проверка
        /// стоит на случай, если формат пакета сменится на список переменной длины.
        /// </remarks>
        public static bool TryValidateAppearance(AppearanceSet set, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            int countBefore = errors.Count;

            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
                ValidateMainPart(APPEARANCE_TITLE, set.MainPart(slot), (CharacterSlot)slot, parts, errors);

            if (set.AttachmentCount > CharacterCatalogLimits.MAX_ATTACHMENTS)
                errors.Add(APPEARANCE_TITLE + ": навесных частей больше " + CharacterCatalogLimits.MAX_ATTACHMENTS);

            for (int index = 0; index < set.AttachmentCount; index++)
                ValidateAttachment(APPEARANCE_TITLE, set.Attachment(index), parts, errors);

            return errors.Count == countBefore;
        }

        private static void ValidatePart(CharacterPart part, HashSet<byte> seenIds, List<string> errors)
        {
            string title = "Часть " + part.Name;

            if (part.Id == NO_PART)
                errors.Add(title + ": ноль зарезервирован под «части нет»");

            if (seenIds.Add(part.Id) == false)
                errors.Add(title + ": номер " + part.Id + " уже занят");

            bool isWidthLimited = part.Slot != CharacterSlot.Attachment;

            if (part.Mesh == null)
                errors.Add(title + ": не задан меш");
            else if (isWidthLimited && IsWidthValid(part.Mesh) == false)
                errors.Add(title + ": шире " + CharacterCatalogLimits.MAX_PART_WIDTH + " м");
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
                errors.Add(title + ": части с номером " + id + " нет в каталоге (слот " + slot + ")");

                return;
            }

            if (part.Slot != slot)
                errors.Add(title + ": часть " + part.Name + " стоит не в своём слоте");
        }

        private static void ValidateAttachment(string title, byte id, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            if (TryFindPart(parts, id, out CharacterPart part) == false)
            {
                errors.Add(title + ": навесной части с номером " + id + " нет в каталоге");

                return;
            }

            if (part.Slot != CharacterSlot.Attachment)
                errors.Add(title + ": часть " + part.Name + " не навесная");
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
