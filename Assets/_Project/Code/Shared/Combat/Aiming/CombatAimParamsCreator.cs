using UnityEngine;

namespace _Project.Code.Shared.Combat.Aiming
{
    public sealed class CombatAimParamsCreator
    {
        public CombatAimParams Create()
        {
            return new CombatAimParams
            {
                MinZoom = 2f,
                MaxZoom = 6f,
                ShoulderOffset = new Vector3(0.75f, 0.237f, 0f),
                PivotOffset = new Vector3(0f, 1.669f, 0f),
                CollisionMargin = 0.1f,
                CollisionProbeRadius = 0.35f
            };
        }
    }
}
