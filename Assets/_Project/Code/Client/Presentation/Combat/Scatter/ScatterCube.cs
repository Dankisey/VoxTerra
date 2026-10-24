using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Scatter
{
    public struct ScatterCube
    {
        public Vector3 Position;
        public float Size;
        public Vector3 Velocity;
        public Color Color;
        public float LifetimeSeconds;

        public bool VanishesInWater;

        public bool IsLying;
        public bool IsGone;
    }
}
