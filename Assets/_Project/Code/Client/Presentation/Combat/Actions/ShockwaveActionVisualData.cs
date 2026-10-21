using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Кольцо волны от ступней: расширяется до границы толчка и гаснет.</summary>
    [Serializable]
    public sealed class ShockwaveActionVisualData : ActionVisualData
    {
        [Min(0.01f)] [SerializeField] private float _radius = 3f;
        [Min(0.01f)] [SerializeField] private float _durationSeconds = 0.4f;
        [Min(0.01f)] [SerializeField] private float _cubeSize = 0.12f;
        [SerializeField] private Color _color = new Color(1f, 0.65f, 0.35f, 0.8f);

        public float Radius => _radius;
        public float DurationSeconds => _durationSeconds;
        public float CubeSize => _cubeSize;
        public Color Color => _color;
    }
}
