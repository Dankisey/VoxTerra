using UnityEngine;

namespace _Project.Code.Shared.World
{
    /// <summary>
    /// Свойства типов блоков: таблицы, индексируемые значением <see cref="BlockType"/>.
    /// </summary>
    /// <remarks>
    /// Именно таблицы, а не <c>switch</c>: этими данными пользуются Burst-job'ы генерации
    /// и меширования, а там нужен доступ по индексу, а не ветвление. Нативные копии
    /// для job'ов раздаёт <see cref="BlockPropertyTables"/>.
    ///
    /// <see cref="IsSolid"/> и <see cref="IsOpaque"/> — <b>разные</b> таблицы, и разошлись
    /// они из-за воды: она не твёрдая и не непрозрачная, но и не воздух. Правило отбрасывания
    /// граней в мешере формулируется через непрозрачность, а не через «сосед не воздух»,
    /// иначе дно под водой исчезнет.
    /// </remarks>
    public static class BlockProperties
    {
        /// <summary>Число типов блоков. Задаёт длину всех таблиц.</summary>
        public const int TYPE_COUNT = 7;

        /// <summary>Участвует ли блок в столкновениях.</summary>
        public static readonly bool[] IsSolid =
        {
            false, // Air
            true,  // Stone
            true,  // Dirt
            true,  // Grass
            true,  // Sand
            false, // Water
            false  // Updraft
        };

        /// <summary>Перекрывает ли блок обзор, то есть надо ли отбрасывать грань соседа.</summary>
        public static readonly bool[] IsOpaque =
        {
            false, // Air
            true,  // Stone
            true,  // Dirt
            true,  // Grass
            true,  // Sand
            false, // Water
            false  // Updraft
        };

        /// <summary>
        /// Цвет типа блока. Текстур нет: цвет едет в вершине меша и домножается на AO.
        /// </summary>
        public static readonly Color32[] Colors =
        {
            new Color32(0, 0, 0, 0),         // Air, никогда не рисуется
            new Color32(120, 120, 120, 0),   // Stone
            new Color32(110, 80, 50, 0),     // Dirt
            new Color32(90, 150, 60, 0),     // Grass
            new Color32(200, 190, 140, 0),   // Sand
            new Color32(60, 110, 200, 0),    // Water
            new Color32(0, 0, 0, 0)          // Updraft, никогда не рисуется
        };
    }
}
