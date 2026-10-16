using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    /// <summary>Опора кисти или стопы лазающего: точка перед гранью блока и направление к этой грани.</summary>
    public readonly struct ClimbHold
    {
        public readonly Vector3 Point;

        /// <summary>Единичный вектор от точки к грани: по нему конечность упирается, вдоль грани — укорачивает ход.</summary>
        public readonly Vector3 ToSurface;

        public ClimbHold(Vector3 point, Vector3 toSurface)
        {
            Point = point;
            ToSurface = toSurface;
        }

        /// <summary>Промежуточная опора на перехвате: точка плавно, а грань — в середине пути.</summary>
        public static ClimbHold Between(ClimbHold from, ClimbHold to, float share)
        {
            Vector3 toSurface = share < 0.5f ? from.ToSurface : to.ToSurface;

            return new ClimbHold(Vector3.Lerp(from.Point, to.Point, share), toSurface);
        }
    }
}
