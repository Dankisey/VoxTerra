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
    }
    }
