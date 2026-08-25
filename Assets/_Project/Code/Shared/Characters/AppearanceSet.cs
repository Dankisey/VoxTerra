using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Внешность персонажа целиком: часть в каждом основном слоте, её цвет и список
    /// навесных частей.
    /// </summary>
    /// <remarks>
    /// Это <b>состояние симуляции</b>, а не данные отображения: внешность принадлежит
    /// сущности, её выдаёт сервер, в вехе M10 она ляжет в сейв. Клиент получает её готовой
    /// и только собирает по ней модель.
    ///
    /// <b>Почему буферы фиксированного размера, а не массивы.</b> Компонент обязан целиком
    /// сниматься снапшотом и восстанавливаться обратно, а массив — это ссылка: снапшот
    /// сохранил бы её, а не содержимое. Структура с фиксированными буферами лежит в памяти
    /// одним куском, копируется присваиванием и уходит в сеть и на диск без аллокаций.
    /// Плата — <c>unsafe</c>, но он спрятан внутрь: снаружи видны только методы.
    ///
    /// <b>Цвет хранится упакованным в <c>uint</c></b>, а не как <c>Color</c>: четыре байта
    /// вместо шестнадцати, и в сеть уходит ровно столько же. Тонировка — это выбор игрока
    /// из палитры, ей не нужна точность float.
    ///
    /// Ноль в номере части означает «части нет». Навесных частей может быть от нуля
    /// до <see cref="CharacterCatalogLimits.MAX_ATTACHMENTS"/>.
    /// </remarks>
    public unsafe struct AppearanceSet
    {
        private fixed byte _mainParts[CharacterCatalogLimits.MAIN_SLOT_COUNT];
        private fixed uint _mainTints[CharacterCatalogLimits.MAIN_SLOT_COUNT];
        private fixed byte _attachments[CharacterCatalogLimits.MAX_ATTACHMENTS];

        private byte _attachmentCount;

        /// <summary>Сколько навесных частей в наборе.</summary>
        public int AttachmentCount => _attachmentCount;

        /// <summary>Собирает набор из пресета каталога.</summary>
        /// <remarks>
        /// Лишние элементы пресета молча отбрасываются, а не роняют сборку: пресет —
        /// это данные в инспекторе, и целостность его проверяет
        /// <see cref="CharacterCatalogValidation.TryValidatePreset"/>, а не тот, кто им
        /// пользуется.
        /// </remarks>
        public static AppearanceSet FromPreset(CharacterPreset preset)
        {
            AppearanceSet set = default(AppearanceSet);

            if (preset == null)
                return set;

            int slots = Mathf.Min(preset.SlotParts.Length, CharacterCatalogLimits.MAIN_SLOT_COUNT);

            for (int slot = 0; slot < slots; slot++)
                set.SetMainPart(slot, preset.SlotParts[slot]);

            int tints = Mathf.Min(preset.SlotTints.Length, CharacterCatalogLimits.MAIN_SLOT_COUNT);

            for (int slot = 0; slot < tints; slot++)
                set.SetMainTint(slot, preset.SlotTints[slot]);

            int attachments = Mathf.Min(preset.Attachments.Length, CharacterCatalogLimits.MAX_ATTACHMENTS);

            for (int i = 0; i < attachments; i++)
                set.AddAttachment(preset.Attachments[i]);

            return set;
        }

        /// <summary>Номер части в основном слоте. Ноль означает «части нет».</summary>
        public byte MainPart(int slot)
        {
            if (slot < 0 || slot >= CharacterCatalogLimits.MAIN_SLOT_COUNT)
                return 0;

            return _mainParts[slot];
        }

        public void SetMainPart(int slot, byte id)
        {
            if (slot < 0 || slot >= CharacterCatalogLimits.MAIN_SLOT_COUNT)
                return;

            _mainParts[slot] = id;
        }

        /// <summary>Цвет тонировки основного слота.</summary>
        public Color32 MainTint(int slot)
        {
            if (slot < 0 || slot >= CharacterCatalogLimits.MAIN_SLOT_COUNT)
                return new Color32(255, 255, 255, 255);

            return Unpack(_mainTints[slot]);
        }

        public void SetMainTint(int slot, Color32 tint)
        {
            if (slot < 0 || slot >= CharacterCatalogLimits.MAIN_SLOT_COUNT)
                return;

            _mainTints[slot] = Pack(tint);
        }

        /// <summary>Номер навесной части по её месту в списке.</summary>
        public byte Attachment(int index)
        {
            if (index < 0 || index >= _attachmentCount)
                return 0;

            return _attachments[index];
        }

        /// <summary>Дописывает навесную часть. Возвращает <c>false</c>, если предел уже набран.</summary>
        public bool AddAttachment(byte id)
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

        /// <summary>Упакованный цвет слота. Нужно только сериализатору.</summary>
        public uint PackedTint(int slot)
        {
            if (slot < 0 || slot >= CharacterCatalogLimits.MAIN_SLOT_COUNT)
                return 0u;

            return _mainTints[slot];
        }

        public void SetPackedTint(int slot, uint packed)
        {
            if (slot < 0 || slot >= CharacterCatalogLimits.MAIN_SLOT_COUNT)
                return;

            _mainTints[slot] = packed;
        }

        /// <summary>
        /// Совпадают ли два набора. По этому сравнению клиент решает, пересобирать ли модель.
        /// </summary>
        public bool SameAs(AppearanceSet other)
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

            for (int i = 0; i < _attachmentCount; i++)
            {
                if (_attachments[i] != other._attachments[i])
                    return false;
            }

            return true;
        }

        /// <summary>Заполнены ли все основные слоты. Пустой набор означает «сервер ещё не прислал».</summary>
        public bool IsFilled()
        {
            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
            {
                if (_mainParts[slot] == 0)
                    return false;
            }

            return true;
        }

        private static uint Pack(Color32 color)
        {
            return color.r | ((uint)color.g << 8) | ((uint)color.b << 16) | ((uint)color.a << 24);
        }

        private static Color32 Unpack(uint packed)
        {
            return new Color32(
                (byte)(packed & 0xFF),
                (byte)((packed >> 8) & 0xFF),
                (byte)((packed >> 16) & 0xFF),
                (byte)((packed >> 24) & 0xFF));
        }
    }
}
