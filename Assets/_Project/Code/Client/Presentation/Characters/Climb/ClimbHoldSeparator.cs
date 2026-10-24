using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Gameplay.Features.Movement;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    public sealed class ClimbHoldSeparator
    {
        public const float MIN_DIRECTION = 0.0005f;
        internal void KeepApart(ref ClimbHold left, ref ClimbHold right, float minGap, in ClimbPoseFrame frame)
        {
            Vector3 between = right.Point - left.Point;
            float distance = between.magnitude;
            if (distance >= minGap)
                return;
            Vector3 apart = distance > MIN_DIRECTION ? between / distance : frame.Right;
            float push = (minGap - distance) * 0.5f;
            left = new ClimbHold(left.Point - AlongSurface(apart, left.ToSurface, frame) * push, left.ToSurface);
            right = new ClimbHold(right.Point + AlongSurface(apart, right.ToSurface, frame) * push, right.ToSurface);
        }

        private Vector3 AlongSurface(Vector3 direction, Vector3 toSurface, in ClimbPoseFrame frame)
        {
            Vector3 along = Vector3.ProjectOnPlane(direction, toSurface);
            return along.sqrMagnitude > MIN_DIRECTION ? along.normalized : Vector3.ProjectOnPlane(frame.Right, toSurface).normalized;
        }
    }
}
