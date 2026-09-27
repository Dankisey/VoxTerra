namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Числа арматуры персонажа, заданные при её сборке в Blender.
    /// </summary>
    /// <remarks>
    /// Рост модели и высота формы — разные числа сознательно: форма на арт-воксель ниже,
    /// иначе персонаж ростом ровно в два блока не проходит под потолком в два блока
    /// («Рост персонажа» в <c>.claude/decisions.md</c>). Правишь <c>HEIGHT</c>
    /// в <c>Tools/Blender/build_character_rig.py</c> — правь и тут; связь держит
    /// тест <c>CharacterCatalogAssetTests</c>.
    /// </remarks>
    public static class CharacterRigConstants
    {
        /// <summary>Рост арматуры в метрах. 32 арт-вокселя.</summary>
        public const float RIG_HEIGHT = 2f;

        /// <summary>
        /// Высота формы столкновений, под которую собрана арматура, в метрах. 31 арт-воксель.
        /// Повторена в <c>PlayerSettings.asset</c>, связь держит тест.
        /// </summary>
        public const float SHAPE_HEIGHT = 1.9375f;

        /// <summary>Масштаб корня модели под заданную высоту формы столкновений.</summary>
        /// <remarks>
        /// Форма — источник истины, модель подгоняется под неё, а не наоборот: иначе художник,
        /// перерисовав шляпу, молча меняет проходимость проёмов. Делится на
        /// <see cref="SHAPE_HEIGHT"/>, а не на <see cref="RIG_HEIGHT"/>, чтобы у штатной формы
        /// масштаб был ровно единица и арт-воксель оставался 1/16 блока.
        /// </remarks>
        public static float ScaleFor(float shapeHeight)
        {
            return shapeHeight / SHAPE_HEIGHT;
        }
    }
}
