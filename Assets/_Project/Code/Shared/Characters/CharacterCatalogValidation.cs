using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Проверка каталога частей: номера, меши, габариты и целостность пресетов.
    /// </summary>
    /// <remarks>
    /// Смысл этой проверки — поймать художника до сборки, а не после. Часть шире коробки
    /// столкновений не падает и не мигает: персонаж просто начинает задевать стены плечом
    /// там, где по симуляции проходит, и объяснение «кривая коллизия» звучит правдоподобно.
    ///
    /// Функции чистые и ничего не логируют: одну и ту же проверку зовёт и тест на настоящем
    /// ассете, и тест на выдуманных данных, и — в вехе M9 — кнопка в инспекторе каталога.
    /// </remarks>
    public static class CharacterCatalogValidation
    {
        private const float WIDTH_TOLERANCE = 0.0001f;

        /// <summary>Габарит части по горизонтали не должен выходить за предел ширины.</summary>
        /// <remarks>
        /// Проверяются только X и Z. По высоте предела нет: шляпа и причёска обязаны быть
        /// выше головы, а коробка столкновений от них не зависит.
        /// </remarks>
        public static bool IsWidthValid(Mesh mesh)
        {
            if (mesh == null)
                return false;

            Vector3 size = mesh.bounds.size;

            return size.x <= CharacterCatalogLimits.MAX_PART_WIDTH + WIDTH_TOLERANCE
                   && size.z <= CharacterCatalogLimits.MAX_PART_WIDTH + WIDTH_TOLERANCE;
        }

        /// <summary>Проверяет список частей. Все найденные ошибки складываются в <paramref name="errors"/>.</summary>
        public static bool TryValidateParts(IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            int countBefore = errors.Count;
            HashSet<byte> seen = new HashSet<byte>();

            for (int i = 0; i < parts.Count; i++)
            {
                CharacterPart part = parts[i];

                if (part.Id == 0)
                    errors.Add("Часть " + part.Name + ": ноль зарезервирован под «части нет»");

                if (seen.Add(part.Id) == false)
                    errors.Add("Часть " + part.Name + ": номер " + part.Id + " уже занят");

                if (part.Mesh == null)
                    errors.Add("Часть " + part.Name + ": не задан меш");
                else if (IsWidthValid(part.Mesh) == false)
                    errors.Add("Часть " + part.Name + ": шире " + CharacterCatalogLimits.MAX_PART_WIDTH_VOXELS + " вокселей");
            }

            return errors.Count == countBefore;
        }

        /// <summary>Проверяет, что пресет ссылается на существующие части и заполняет все основные слоты.</summary>
        public static bool TryValidatePreset(CharacterPreset preset, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            int countBefore = errors.Count;

            if (preset.SlotParts.Length != CharacterCatalogLimits.MAIN_SLOT_COUNT)
                errors.Add("Пресет " + preset.Name + ": слотов должно быть " + CharacterCatalogLimits.MAIN_SLOT_COUNT);

            if (preset.SlotTints.Length != CharacterCatalogLimits.MAIN_SLOT_COUNT)
                errors.Add("Пресет " + preset.Name + ": цветов должно быть " + CharacterCatalogLimits.MAIN_SLOT_COUNT);

            int slotCount = Mathf.Min(preset.SlotParts.Length, CharacterCatalogLimits.MAIN_SLOT_COUNT);

            for (int slot = 0; slot < slotCount; slot++)
            {
                byte id = preset.SlotParts[slot];

                if (TryFind(parts, id, out CharacterPart part) == false)
                {
                    errors.Add("Пресет " + preset.Name + ": части с номером " + id + " нет в каталоге");

                    continue;
                }

                if (part.Slot != (CharacterSlot)slot)
                    errors.Add("Пресет " + preset.Name + ": часть " + part.Name + " стоит не в своём слоте");
            }

            if (preset.Attachments.Length > CharacterCatalogLimits.MAX_ATTACHMENTS)
                errors.Add("Пресет " + preset.Name + ": навесных частей больше " + CharacterCatalogLimits.MAX_ATTACHMENTS);

            for (int i = 0; i < preset.Attachments.Length; i++)
            {
                byte id = preset.Attachments[i];

                if (TryFind(parts, id, out CharacterPart part) == false)
                {
                    errors.Add("Пресет " + preset.Name + ": навесной части с номером " + id + " нет в каталоге");

                    continue;
                }

                if (part.Slot != CharacterSlot.Attachment)
                    errors.Add("Пресет " + preset.Name + ": часть " + part.Name + " не навесная");
            }

            return errors.Count == countBefore;
        }

        /// <summary>
        /// Проверяет набор внешности, пришедший от клиента: все ли части существуют и стоят
        /// ли они в своих слотах.
        /// </summary>
        /// <remarks>
        /// Это серверная проверка запроса, а не проверка данных в инспекторе, и потому она
        /// обязана быть недоверчивой: клиент шлёт намерение, и номер части в намерении может
        /// быть любым байтом (инвариант 10 в <c>CLAUDE.md</c>).
        ///
        /// Предел числа навесных частей здесь тоже проверяется, хотя переступить его нечем:
        /// <see cref="AppearanceSet"/> больше <see cref="CharacterCatalogLimits.MAX_ATTACHMENTS"/>
        /// не вмещает по построению, а в пакете под них отведён блок фиксированной длины.
        /// Проверка стоит на случай, если формат когда-нибудь сменится на список переменной
        /// длины: тогда она уже на месте, а не забыта.
        /// </remarks>
        public static bool TryValidateAppearance(AppearanceSet set, IReadOnlyList<CharacterPart> parts, List<string> errors)
        {
            int countBefore = errors.Count;

            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
            {
                byte id = set.MainPart(slot);

                if (TryFind(parts, id, out CharacterPart part) == false)
                {
                    errors.Add("Внешность: части с номером " + id + " нет в каталоге (слот " + (CharacterSlot)slot + ")");

                    continue;
                }

                if (part.Slot != (CharacterSlot)slot)
                    errors.Add("Внешность: часть " + part.Name + " стоит не в своём слоте");
            }

            if (set.AttachmentCount > CharacterCatalogLimits.MAX_ATTACHMENTS)
                errors.Add("Внешность: навесных частей больше " + CharacterCatalogLimits.MAX_ATTACHMENTS);

            for (int i = 0; i < set.AttachmentCount; i++)
            {
                byte id = set.Attachment(i);

                if (TryFind(parts, id, out CharacterPart part) == false)
                {
                    errors.Add("Внешность: навесной части с номером " + id + " нет в каталоге");

                    continue;
                }

                if (part.Slot != CharacterSlot.Attachment)
                    errors.Add("Внешность: часть " + part.Name + " не навесная");
            }

            return errors.Count == countBefore;
        }

        private static bool TryFind(IReadOnlyList<CharacterPart> parts, byte id, out CharacterPart found)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i].Id != id)
                    continue;

                found = parts[i];

                return true;
            }

            found = null;

            return false;
        }
    }
}
