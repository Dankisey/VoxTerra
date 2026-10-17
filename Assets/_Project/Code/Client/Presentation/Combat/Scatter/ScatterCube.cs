using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Scatter
{
    /// <summary>Один кубик разлёта вокселей: где он, какой величины, куда летит, какого цвета и сколько проживёт.</summary>
    /// <remarks>Позиция — центр кубика в мире. Кубик не вращается: так он остаётся вокселем в воксельном мире.</remarks>
    public struct ScatterCube
    {
        public Vector3 Position;
        public float Size;
        public Vector3 Velocity;
        public Color Color;
        public float LifetimeSeconds;

        /// <summary>Брызги: упав в воду, кубик пропадает, а не тонет до дна.</summary>
        public bool VanishesInWater;

        public bool IsLying;
        public bool IsGone;
    }
}
