using System;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>
    /// Настройки виртуального прицела в боевом режиме. Эти числа влияют на направление
    /// серверных атак, поэтому клиент получает их от сервера вместе с combat-контентом.
    /// </summary>
    [Serializable]
    public struct CombatAimParams
    {
        [InspectorName("Minimum distance")]
        [Tooltip("Ближняя граница расстояния боевой камеры.")]
        [Min(0f)] public float MinZoom;

        [InspectorName("Maximum distance")]
        [Tooltip("Дальняя граница расстояния боевой камеры.")]
        [Min(0f)] public float MaxZoom;

        [Tooltip("Сдвиг камеры в сторону плеча относительно персонажа.")]
        public Vector3 ShoulderOffset;

        [Tooltip("Точка, вокруг которой боевая камера вращается, относительно ступней персонажа.")]
        public Vector3 PivotOffset;

        [Tooltip("Минимальный зазор между боевой камерой и воксельным блоком.")]
        [Min(0f)] public float CollisionMargin;

        public static CombatAimParams Default => new CombatAimParams
        {
            MinZoom = 2f,
            MaxZoom = 6f,
            ShoulderOffset = new Vector3(0.75f, 0.24f, 0f),
            PivotOffset = new Vector3(0f, 1.48f, 0f),
            CollisionMargin = 0.1f
        };
    }
}
