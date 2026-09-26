namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Числа арматуры четвероногого — те, что заданы при её сборке в Blender.
    /// </summary>
    /// <remarks>
    /// Та же пара, что у персонажа (<see cref="CharacterRigConstants"/>): число задано
    /// в скрипте <c>Tools/Blender/build_quadruped_rig.py</c>, повторено здесь, и связи между
    /// ними нет. Её держит тест <c>QuadrupedAssetTests</c>, который читает настоящий FBX.
    /// Без теста повторится грабля M2, где меш капсулы молча разъехался с формой.
    ///
    /// Шагатель эти числа не читает: пояса и высоты суставов он снимает с позы покоя
    /// арматуры сам. Константы нужны, чтобы правка скрипта не прошла незамеченной.
    /// </remarks>
    public static class QuadrupedRigConstants
    {
        /// <summary>Высота плечевого и тазового суставов над ступнями, метры. 10 арт-вокселей.</summary>
        public const float JOINT_HEIGHT = 0.625f;

        /// <summary>Высота щиколотки над ступнями. Стопа в 2 вокселя ложится подошвой в ноль.</summary>
        public const float ANKLE_HEIGHT = 0.125f;

        /// <summary>Насколько пояса вынесены вперёд и назад от корня, метры. 8 арт-вокселей.</summary>
        public const float GIRDLE_OFFSET = 0.5f;

        /// <summary>Насколько ноги отведены от средней линии, метры. 3 арт-вокселя.</summary>
        public const float LEG_SIDE = 0.1875f;
    }
}
