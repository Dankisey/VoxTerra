using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Death
{
    /// <summary>Один кубик рассыпавшегося тела: где он, куда летит, какого цвета и сколько проживёт.</summary>
    /// <remarks>Позиция — центр кубика в мире. Кубик не вращается: так он остаётся вокселем в воксельном мире.</remarks>
    public struct ShatterCube
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public Color Color;
        public float LifetimeSeconds;

        public bool IsLying;
    }
}
