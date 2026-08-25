namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Числа самой арматуры — те, что заданы при её сборке в Blender.
    /// </summary>
    /// <remarks>
    /// Арматура на всех гуманоидов одна, а различаются они масштабом корня. Масштаб при этом
    /// не проставляется руками, а выводится из высоты формы столкновений: <c>высота / рост
    /// арматуры</c>. Именно здесь лежит второе число этой дроби.
    ///
    /// Правишь <c>HEIGHT</c> в <c>Tools/Blender/build_character_rig.py</c> — правь и тут:
    /// связи между ними нет, и компилятор о расхождении не скажет. Тест
    /// <c>CharacterRigTests</c> её стережёт.
    /// </remarks>
    public static class CharacterRigConstants
    {
        /// <summary>Рост арматуры, под который она собрана, в метрах. 27 арт-вокселей.</summary>
        public const float RIG_HEIGHT = 1.6875f;
    }
}
