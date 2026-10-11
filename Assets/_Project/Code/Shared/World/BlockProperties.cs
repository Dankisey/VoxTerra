using UnityEngine;

namespace _Project.Code.Shared.World
{
    /// <summary>Таблицы, индексируемые значением <see cref="BlockType"/>.</summary>
    /// <remarks>
    /// Таблицы, а не <c>switch</c>: Burst-заданиям нужен доступ по индексу. Нативные копии для заданий
    /// раздаёт <see cref="BlockPropertyTables"/>.
    /// </remarks>
    public static class BlockProperties
    {
        /// <summary>Число типов блоков. Задаёт длину всех таблиц.</summary>
        public const int TYPE_COUNT = 7;

        /// <summary>Участвует в столкновениях.</summary>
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

        /// <summary>Перекрывает обзор: грань соседа отбрасывается.</summary>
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
