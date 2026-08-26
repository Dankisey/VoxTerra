namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Числа, которыми ограничен каталог частей и любой набор внешности.
    /// </summary>
    /// <remarks>
    /// Лежат отдельно, потому что их читают трое: проверка каталога, сборщик персонажа
    /// на клиенте и проверка запроса смены внешности на сервере. Последняя — причина, по
    /// которой предел навесных частей вообще существует: без него клиент присылает список
    /// на тысячу шляп, и сервер честно их все реплицирует.
    /// </remarks>
    public static class CharacterCatalogLimits
    {
        /// <summary>Сколько основных слотов у персонажа. Каждый заполнен всегда.</summary>
        public const int MAIN_SLOT_COUNT = 6;

        /// <summary>Предельное число навесных частей на персонажа.</summary>
        public const int MAX_ATTACHMENTS = 8;

        /// <summary>Арт-воксель персонажа в метрах: 1/16 блока мира.</summary>
        public const float ART_VOXEL_SIZE = 0.0625f;

        /// <summary>
        /// Предельная ширина части в вокселях. Коробка столкновений — 0.8 м, то есть
        /// 12.8 вокселя; округляем вниз.
        /// </summary>
        /// <remarks>
        /// Проверяется при этом <see cref="MAX_PART_WIDTH"/>, то есть метры, а не число
        /// вокселей: часть двойной кратности укладывается в тот же предел двадцатью
        /// четырьмя своими вокселями.
        /// </remarks>
        public const int MAX_PART_WIDTH_VOXELS = 12;

        /// <summary>Та же предельная ширина в метрах.</summary>
        public const float MAX_PART_WIDTH = MAX_PART_WIDTH_VOXELS * ART_VOXEL_SIZE;
    }
}
