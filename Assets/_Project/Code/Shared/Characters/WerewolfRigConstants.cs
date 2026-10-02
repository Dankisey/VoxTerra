namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Числа арматуры волколака, заданные в <c>Tools/Blender/build_werewolf_rig.py</c>.
    /// </summary>
    /// <remarks>
    /// Шагатель их не читает — пояса и высоты суставов он снимает с позы покоя сам. Константы
    /// нужны тестам <c>WerewolfLegsAssetTests</c> и <c>WerewolfAssetTests</c>, которые сверяют их
    /// с настоящим FBX: части висят ровно в начале своих костей, и правка скрипта, не дошедшая
    /// до кода, увела бы пасть с морды или ноги из-под пояса незаметно.
    /// </remarks>
    public static class WerewolfRigConstants
    {
        /// <summary>Высота плечевого и тазового суставов над ступнями, метры. 10 арт-вокселей.</summary>
        public const float JOINT_HEIGHT = 0.625f;

        /// <summary>Высота щиколотки над ступнями. Стопа в 2 вокселя ложится подошвой в ноль.</summary>
        public const float ANKLE_HEIGHT = 0.125f;

        /// <summary>Вынос поясов вперёд и назад от корня, метры. 8 арт-вокселей.</summary>
        public const float GIRDLE_OFFSET = 0.5f;

        /// <summary>Отвод ног от средней линии, метры. 3 арт-вокселя.</summary>
        public const float LEG_SIDE = 0.1875f;

        /// <summary>Затылок — начало кости головы, вперёд от корня, метры. 13 арт-вокселей.</summary>
        public const float HEAD_JOINT_FORWARD = 0.8125f;

        /// <summary>Высота затылка над ступнями. 15 арт-вокселей.</summary>
        public const float HEAD_JOINT_HEIGHT = 0.9375f;

        /// <summary>Шарнир нижней челюсти вперёд от корня. 14 арт-вокселей.</summary>
        public const float JAW_HINGE_FORWARD = 0.875f;

        /// <summary>Высота шарнира челюсти — ровно низ верхней части морды. 13 арт-вокселей.</summary>
        public const float JAW_HINGE_HEIGHT = 0.8125f;

        /// <summary>Корень хвоста — начало кости хвоста, назад от корня, метры. 11 арт-вокселей: задний край крупа.</summary>
        public const float TAIL_ROOT_BACK = 0.6875f;

        /// <summary>Высота корня хвоста над ступнями. 13 арт-вокселей: под верхом крупа.</summary>
        public const float TAIL_ROOT_HEIGHT = 0.8125f;
    }
}
