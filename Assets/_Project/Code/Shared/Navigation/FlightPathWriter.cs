using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Записывает проверенный воздушный маршрут с подъёмом до горизонтали и спуском после неё.</summary>
    public static class FlightPathWriter
    {
        /// <param name="keepsStartHeight">Первая колонка поверхностного пути остаётся на высоте старта, если та выше.</param>
        public static void Write(PathQuery query, NativeList<int3> cells, NativeList<PathWaypoint> waypoints, bool isLocal, bool keepsStartHeight)
        {
            waypoints.Clear();
            Add(query.StartFeet, waypoints);

            for (int index = 0; index < cells.Length; index++)
            {
                float3 feet = isLocal
                    ? FlightStepRules.AirFeetOf(cells[index], query)
                    : FlightStepRules.SurfaceFeetOf(cells[index], query);
                bool isStartColumn = index == 0;

                if (keepsStartHeight && isStartColumn)
                    feet.y = math.max(feet.y, query.StartFeet.y);

                AddLeg(feet, waypoints);
            }
        }

        public static void AddLeg(float3 to, NativeList<PathWaypoint> waypoints)
        {
            float3 from = waypoints[waypoints.Length - 1].Feet;
            float height = math.max(from.y, to.y);
            Add(new float3(from.x, height, from.z), waypoints);
            Add(new float3(to.x, height, to.z), waypoints);
            Add(to, waypoints);
        }

        private static void Add(float3 feet, NativeList<PathWaypoint> waypoints)
        {
            bool repeatsPrevious = waypoints.Length > 0 && math.distancesq(waypoints[waypoints.Length - 1].Feet, feet) <= math.EPSILON;

            if (repeatsPrevious == false)
                waypoints.Add(new PathWaypoint { Feet = feet, Move = PathMove.Fly });
        }
    }
}
