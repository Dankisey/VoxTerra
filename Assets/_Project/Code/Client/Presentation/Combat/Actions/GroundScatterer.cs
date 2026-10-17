using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Scatter;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Ставит кубики разлёта из земли или воды: на поверхность вокруг точки удара, с разлётом от неё.</summary>
    /// <remarks>Каналы бросков точки не пересекаются с каналами запуска <see cref="ScatterLaunch"/>.</remarks>
    public sealed class GroundScatterer
    {
        private const int DISTANCE_CHANNEL = 1;
        private const int ANGLE_CHANNEL = 2;
        private const float HALF = 0.5f;
        private const float FULL_TURN = Mathf.PI * 2f;

        /// <param name="hitPoint">Точка удара на верхней грани блока.</param>
        /// <param name="isWater">Брызги: кубики пропадут, упав обратно в воду.</param>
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
                    Velocity = ScatterLaunch.VelocityOf(position, hitPoint, seed, index, visual.Motion),
                    Color = color,
                    LifetimeSeconds = ScatterLaunch.LifetimeOf(seed, index, visual.Motion),
                    VanishesInWater = isWater
                });
            }
        }

        /// <remarks>Корень из доли расстояния даёт равномерную точку в круге, а не сгусток у середины.</remarks>
        private static Vector3 PositionOf(GroundScatterActionVisualData visual, Vector3 hitPoint, uint seed, int index)
        {
            float distance = visual.SpreadRadius * Mathf.Sqrt(SeededFraction.Of(seed, index, DISTANCE_CHANNEL));
            float angle = SeededFraction.Of(seed, index, ANGLE_CHANNEL) * FULL_TURN;
            Vector3 sideways = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;

            return hitPoint + sideways + Vector3.up * (visual.CubeSize * HALF);
        }
    }
}
