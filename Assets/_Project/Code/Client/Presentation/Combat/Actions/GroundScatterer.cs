using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Scatter;
using UnityEngine;
using _Project.Code.Client.Presentation.Combat;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    public sealed class GroundScatterer
    {
        private const int DISTANCE_CHANNEL = 1;
        private const int ANGLE_CHANNEL = 2;
        private const float HALF = 0.5f;
        private const float FULL_TURN = Mathf.PI * 2f;
        private readonly ScatterLaunch _scatterLaunch;
        private readonly SeededFraction _seededFraction;

        public GroundScatterer(ScatterLaunch scatterLaunchDependency, SeededFraction seededFractionDependency)
        {
            _scatterLaunch = scatterLaunchDependency;
            _seededFraction = seededFractionDependency;
        }

        public void Scatter(GroundScatterActionVisualData visual, Vector3 hitPoint, Color color, bool isWater, uint seed, List<ScatterCube> cubes)
        {
            cubes.Clear();

            for (int index = 0; index < visual.Count; index++)
            {
                Vector3 position = PositionOf(visual, hitPoint, seed, index);

                cubes.Add(new ScatterCube
                {
                    Position = position,
                    Size = visual.CubeSize,
                    Velocity = _scatterLaunch.VelocityOf(position, hitPoint, seed, index, visual.Motion),
                    Color = color,
                    LifetimeSeconds = _scatterLaunch.LifetimeOf(seed, index, visual.Motion),
                    VanishesInWater = isWater
                });
            }
        }

        private Vector3 PositionOf(GroundScatterActionVisualData visual, Vector3 hitPoint, uint seed, int index)
        {
            float distance = visual.SpreadRadius * Mathf.Sqrt(_seededFraction.Of(seed, index, DISTANCE_CHANNEL));
            float angle = _seededFraction.Of(seed, index, ANGLE_CHANNEL) * FULL_TURN;
            Vector3 sideways = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;

            return hitPoint + sideways + Vector3.up * (visual.CubeSize * HALF);
        }
    }
}
