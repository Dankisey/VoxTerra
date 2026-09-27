namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Числа арматуры четвероногого, заданные в <c>Tools/Blender/build_quadruped_rig.py</c>.
    /// </summary>
    /// <remarks>
    /// Шагатель их не читает — пояса и высоты суставов он снимает с позы покоя сам. Константы
    /// нужны тесту <c>QuadrupedAssetTests</c>, который сверяет их с настоящим FBX, чтобы правка
    /// скрипта не прошла незамеченной.
    /// </remarks>
    public static class QuadrupedRigConstants
    {
        /// <summary>Высота плечевого и тазового суставов над ступнями, метры. 10 арт-вокселей.</summary>
        public const float JOINT_HEIGHT = 0.625f;

        /// <summary>Высота щиколотки над ступнями. Стопа в 2 вокселя ложится подошвой в ноль.</summary>
        public const float ANKLE_HEIGHT = 0.125f;

        /// <summary>Вынос поясов вперёд и назад от корня, метры. 8 арт-вокселей.</summary>
        public const float GIRDLE_OFFSET = 0.5f;

        /// <summary>Отвод ног от средней линии, метры. 3 арт-вокселя.</summary>
        public const float LEG_SIDE = 0.1875f;
    }
}
