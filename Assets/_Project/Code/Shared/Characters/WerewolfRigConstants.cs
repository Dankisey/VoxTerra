namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Числа арматуры волколака, заданные в <c>Tools/Blender/build_werewolf_rig.py</c>.
    /// </summary>
    /// <remarks>
    /// Шагатель их не читает — снимает с позы покоя сам. Константы нужны тестам, которые сверяют их
    /// с настоящим FBX: правка скрипта, не дошедшая до кода, незаметно увела бы пасть с морды или ноги из-под пояса.
    /// </remarks>
    public static class WerewolfRigConstants
    {
        /// <summary>Высота плечевого и тазового суставов над ступнями, метры.</summary>
        public const float JOINT_HEIGHT = 0.625f;

        /// <summary>Высота щиколотки над ступнями: стопа ложится подошвой в ноль.</summary>
        public const float ANKLE_HEIGHT = 0.125f;

        /// <summary>Вынос поясов вперёд и назад от корня, метры.</summary>
        public const float GIRDLE_OFFSET = 0.5f;

        /// <summary>Отвод ног от средней линии, метры.</summary>
        public const float LEG_SIDE = 0.1875f;

        /// <summary>Затылок — начало кости головы, вперёд от корня, метры.</summary>
        public const float HEAD_JOINT_FORWARD = 0.8125f;

        /// <summary>Высота затылка над ступнями.</summary>
        public const float HEAD_JOINT_HEIGHT = 0.9375f;

        /// <summary>Шарнир нижней челюсти вперёд от корня.</summary>
        public const float JAW_HINGE_FORWARD = 0.875f;

        /// <summary>Высота шарнира челюсти — ровно низ верхней части морды.</summary>
        public const float JAW_HINGE_HEIGHT = 0.8125f;

        /// <summary>Корень хвоста — начало кости хвоста, назад от корня, метры: задний край крупа.</summary>
        public const float TAIL_ROOT_BACK = 0.6875f;

        /// <summary>Высота корня хвоста над ступнями: под верхом крупа.</summary>
        public const float TAIL_ROOT_HEIGHT = 0.8125f;
    }
}
