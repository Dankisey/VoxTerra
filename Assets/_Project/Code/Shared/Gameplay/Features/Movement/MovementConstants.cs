namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Пороги корректности алгоритма, а не настройки ощущений — крутить их не нужно.</summary>
    public static class MovementConstants
    {
        public const float MIN_DIRECTION_LENGTH_SQUARED = 0.0001f;

        /// <summary>Мельче не разводится, иначе капсулы вплотную дрожат.</summary>
        public const float MIN_RESOLVED_OVERLAP = 0.001f;

        /// <summary>Ближе направление расталкивания не посчитать — разводим по заранее выбранной оси.</summary>
        public const float MIN_SEPARATION_DISTANCE = 0.0001f;

        /// <summary>Сжатие коробки по горизонтали: без него персонаж у стены дрожит.</summary>
        public const float COLLISION_EPSILON = 0.001f;

        /// <summary>Больше погрешности приземления и меньше пролёта за тик.</summary>
        public const float GROUND_PROBE_DEPTH = 0.02f;
    }
}
