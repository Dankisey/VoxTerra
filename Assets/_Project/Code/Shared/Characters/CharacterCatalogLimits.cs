namespace _Project.Code.Shared.Characters
{
    /// <remarks>
    /// Читают трое: проверка каталога, сборщик персонажа и серверная проверка запроса смены
    /// внешности. Ради последней и существует предел навесных частей: без него клиент пришлёт
    /// тысячу шляп, и сервер честно их все реплицирует.
    /// </remarks>
    public static class CharacterCatalogLimits
    {
        /// <summary>Основные слоты заполнены всегда.</summary>
        public const int MAIN_SLOT_COUNT = 6;

        public const int MAX_ATTACHMENTS = 8;

        /// <summary>Арт-воксель персонажа в метрах.</summary>
        public const float ART_VOXEL_SIZE = 0.0625f;

        /// <summary>
        /// Ширина коробки столкновений в арт-вокселях, округлённая вниз. Проверяется
        /// при этом ширина в метрах: часть двойной кратности укладывается в тот же предел
        /// вдвое большим числом своих вокселей.
        /// </summary>
        public const int MAX_PART_WIDTH_VOXELS = 12;

        public const float MAX_PART_WIDTH = MAX_PART_WIDTH_VOXELS * ART_VOXEL_SIZE;
    }
}
