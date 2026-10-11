namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Числа арматуры персонажа, заданные при её сборке в Blender.
    /// </summary>
    /// <remarks>Правишь <c>HEIGHT</c> в <c>Tools/Blender/build_character_rig.py</c> — правь и тут.</remarks>
    public static class CharacterRigConstants
    {
        /// <summary>Рост арматуры в метрах. 32 арт-вокселя.</summary>
        public const float RIG_HEIGHT = 2f;

        /// <summary>
        /// Высота формы столкновений, под которую собрана арматура, в метрах. 31 арт-воксель:
        /// на воксель ниже модели, чтобы проходить под потолком в два блока.
        /// </summary>
        public const float SHAPE_HEIGHT = 1.9375f;

        /// <summary>Масштаб корня модели под заданную высоту формы столкновений.</summary>
        /// <remarks>
        /// Форма — источник истины: иначе художник, перерисовав шляпу, молча менял бы проходимость проёмов.
        /// Делится на <see cref="SHAPE_HEIGHT"/>, а не на <see cref="RIG_HEIGHT"/>: у штатной формы масштаб ровно единица.
        /// </remarks>
        public static float ScaleFor(float shapeHeight)
        {
            return shapeHeight / SHAPE_HEIGHT;
        }
    }
}
