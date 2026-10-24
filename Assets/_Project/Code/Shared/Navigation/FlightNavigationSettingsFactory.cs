namespace _Project.Code.Shared.Navigation
{
    public sealed class FlightNavigationSettingsFactory
    {
        public FlightNavigationSettings Create()
        {
            return new FlightNavigationSettings
            {
                SurfaceRiseBlocks = 6,
                SurfaceDropBlocks = 8,
                SurfaceSearchDepth = 64,
                GroundClearance = 0.25f,
                GoalHeightOffset = 0.5f,
                LocalRadius = 6f,
                LevelTolerance = 0.25f
            };
        }
    }
}
