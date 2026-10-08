using System;
using UnityEngine;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Коридор над рельефом и ограниченный воздушный доводчик у врага.</summary>
    [Serializable]
    public struct FlightNavigationSettings
    {
        [Tooltip("Highest surface rise between neighbouring columns, in blocks.")]
        [Min(1)] public int SurfaceRiseBlocks;

        [Tooltip("Deepest surface drop between neighbouring columns, in blocks.")]
        [Min(1)] public int SurfaceDropBlocks;

        [Tooltip("How far below an airborne start to look for its surface, in blocks.")]
        [Min(1)] public int SurfaceSearchDepth;

        [Tooltip("Minimum clearance between the flying feet and solid ground or water, in meters.")]
        [Min(0.01f)] public float GroundClearance;

        [Tooltip("Flight feet height above the feet of a living enemy, in meters.")]
        public float GoalHeightOffset;

        [Tooltip("Horizontal distance that enables local air movement. Its search cube has the same radius.")]
        [Min(1f)] public float LocalRadius;

        [Tooltip("Allowed height error when reaching a flight waypoint or goal, in meters.")]
        [Min(0.01f)] public float LevelTolerance;

        public static FlightNavigationSettings Default => new FlightNavigationSettings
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
