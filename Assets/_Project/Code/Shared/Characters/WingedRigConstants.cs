namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Числа арматуры крылатого, заданные в <c>Tools/Blender/build_winged_rig.py</c>.
    /// </summary>
    /// <remarks>
    /// Код их не читает — позу покоя вью снимает с самой арматуры. Константы нужны тесту
    /// <c>WingedAssetTests</c>, который сверяет их с настоящим FBX, чтобы правка скрипта
    /// не прошла незамеченной.
    /// </remarks>
    public static class WingedRigConstants
    {
        /// <summary>Высота таза над стопами, метры. 5 арт-вокселей: лапки висят под телом.</summary>
        public const float HIP_HEIGHT = 0.3125f;

        /// <summary>Высота щиколотки над стопами.</summary>
        public const float ANKLE_HEIGHT = 0.0625f;

        /// <summary>Высота плечевого сустава крыла над стопами: на воксель выше таза.</summary>
        public const float WING_HEIGHT = 0.375f;

        /// <summary>Отвод плечевого сустава крыла от средней линии.</summary>
        public const float WING_ROOT_SIDE = 0.125f;

        /// <summary>Полуразмах: от средней линии до кончика крыла в позе покоя, 20 арт-вокселей.</summary>
        public const float WING_TIP_SIDE = 1.25f;
    }
}
