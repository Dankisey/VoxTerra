namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public static class MovementConstants
    {
        public const float MIN_DIRECTION_LENGTH_SQUARED = 0.0001f;

        public const float MIN_RESOLVED_OVERLAP = 0.001f;

        public const float MIN_SEPARATION_DISTANCE = 0.0001f;

        public const float COLLISION_EPSILON = 0.001f;

        public const float GROUND_PROBE_DEPTH = 0.02f;
    }
}
