namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>
    /// Константы движения, общие для всех персонажей.
    /// </summary>
    /// <remarks>
    /// Значения подобраны под «одна единица мира = один метр» и будут пересмотрены,
    /// когда в вехе M3 определится масштаб блока. То, что различается между персонажами
    /// (скорость бега, сила прыжка), константой не является и лежит в компонентах.
    /// </remarks>
    public static class MovementConstants
    {
        /// <summary>Ускорение свободного падения. Заметно больше земного — так прыжок ощущается отзывчивее.</summary>
        public const float GRAVITY = -25f;

        /// <summary>Предел скорости падения: без него после долгого падения персонаж проскакивает сквозь землю за один тик.</summary>
        public const float TERMINAL_FALL_SPEED = -50f;

        /// <summary>Высота земли в вертикальном срезе. В вехе M3 её заменит опрос воксельной сетки.</summary>
        public const float GROUND_HEIGHT = 0f;

        /// <summary>Доля разницы углов, отрабатываемая за тик при развороте на ходу.</summary>
        public const float TURN_RESPONSIVENESS = 20f;

        /// <summary>Ниже этой длины направление считается отсутствующим: разворачиваться не на что.</summary>
        public const float MIN_DIRECTION_LENGTH_SQUARED = 0.0001f;

        /// <summary>
        /// Перекрытие капсул мельче этого не разводится: иначе две стоящие вплотную капсулы
        /// каждый тик расталкивают друг друга и заметно дрожат.
        /// </summary>
        public const float MIN_RESOLVED_OVERLAP = 0.001f;

        /// <summary>
        /// Ниже этого расстояния между осями капсул направление расталкивания уже не посчитать:
        /// капсулы стоят в одной точке, и разводить их приходится по заранее выбранной оси.
        /// </summary>
        public const float MIN_SEPARATION_DISTANCE = 0.0001f;

        /// <summary>Допуск по высоте, в пределах которого персонаж считается стоящим на земле.</summary>
        public const float GROUND_CONTACT_TOLERANCE = 0.001f;
    }
}
