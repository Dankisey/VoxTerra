using System;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Aiming
{
    /// <summary>
    /// Настройки виртуального прицела в боевом режиме. Эти числа влияют на направление
    /// серверных атак, поэтому клиент получает их от сервера вместе с combat-контентом.
    /// </summary>
    [Serializable]
    public struct CombatAimParams
    {
        [InspectorName("Minimum distance")]
        [Tooltip("Closest the combat camera may sit behind the character, in meters.")]
        [Min(0f)] public float MinZoom;

        [InspectorName("Maximum distance")]
        [Tooltip("Furthest the combat camera may sit behind the character, in meters.")]
        [Min(0f)] public float MaxZoom;

        [Tooltip("Offset of the camera toward the shoulder. Grows with distance, so the character keeps the same place on screen at every zoom.")]
        public Vector3 ShoulderOffset;

        [Tooltip("Point the combat camera orbits, measured from the feet of the character.")]
        public Vector3 PivotOffset;

        [Tooltip("Smallest gap the combat camera keeps between itself and a solid block, in meters.")]
        [Min(0f)] public float CollisionMargin;

        [Tooltip("How wide the camera is when it looks for blocks, in meters. Half the near plane is about right: a camera that only tests a single line ends up inside a slope beside that line and sees through the world.")]
        [Min(0f)] public float CollisionProbeRadius;

        public static CombatAimParams Default => new CombatAimParams
        {
            MinZoom = 2f,
            MaxZoom = 6f,
            ShoulderOffset = new Vector3(0.75f, 0.237f, 0f),
            PivotOffset = new Vector3(0f, 1.4815f, 0f),
            CollisionMargin = 0.1f,
            CollisionProbeRadius = 0.35f
        };
    }
}
