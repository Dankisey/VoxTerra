using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    public readonly struct ClimbHold
    {
        public readonly Vector3 Point;

        public readonly Vector3 ToSurface;

        public ClimbHold(Vector3 point, Vector3 toSurface)
        {
            Point = point;
            ToSurface = toSurface;
        }

        public static ClimbHold Between(ClimbHold from, ClimbHold to, float share)
        {
            Vector3 toSurface = share < 0.5f ? from.ToSurface : to.ToSurface;

            return new ClimbHold(Vector3.Lerp(from.Point, to.Point, share), toSurface);
        }
    }
}
