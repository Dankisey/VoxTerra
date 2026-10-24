using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    public sealed class ClimbHoldBlender
    {
        public ClimbHold Between(ClimbHold from, ClimbHold to, float share)
        {
            Vector3 toSurface = share < 0.5f ? from.ToSurface : to.ToSurface;
            return new ClimbHold(Vector3.Lerp(from.Point, to.Point, share), toSurface);
        }
    }
}
