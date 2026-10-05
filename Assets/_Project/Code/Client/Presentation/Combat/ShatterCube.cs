using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Один кубик рассыпавшегося тела: где он, куда летит, какого цвета и сколько проживёт.</summary>
    /// <remarks>Позиция — центр кубика в мире. Кубик не вращается: так он остаётся вокселем в воксельном мире.</remarks>
    public struct ShatterCube
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public Color Color;
        public float LifetimeSeconds;

        /// <summary>Лежит ли кубик на блоке: тогда он не прыгает, а только доскальзывает.</summary>
        public bool IsLying;
    }
}
