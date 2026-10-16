using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    /// <summary>Полоска здоровья над недавно ударенным бойцом — игроком или существом.</summary>
    [Serializable]
    public sealed class HealthBarSettings
    {
        [Tooltip("How long the bar stays after the last hit, in ticks. 30 ticks are one second.")]
        [Min(1)] [SerializeField] private int _shownTicks = 90;

        [Tooltip("Width of a full bar, in meters.")]
        [Min(0.05f)] [SerializeField] private float _width = 0.9f;

        [Tooltip("Height of the bar, in meters.")]
        [Min(0.01f)] [SerializeField] private float _height = 0.1f;

        [Tooltip("Gap between the top of the body and the bar, in meters.")]
        [Min(0f)] [SerializeField] private float _gapAboveBody = 0.35f;

        [Tooltip("Colour of the empty part of the bar.")]
        [SerializeField] private Color _backgroundColor = new Color(0.05f, 0.05f, 0.05f, 0.8f);

        [Tooltip("Colour of the health left.")]
        [SerializeField] private Color _fillColor = new Color(0.85f, 0.12f, 0.08f, 1f);

        public int ShownTicks => _shownTicks;
        public float Width => _width;
        public float Height => _height;
        public float GapAboveBody => _gapAboveBody;
        public Color BackgroundColor => _backgroundColor;
        public Color FillColor => _fillColor;
    }
}
