using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace _Project.Code.Client.Presentation.Combat.Stagger
{
    /// <summary>Кубики ошеломления: размер, круговое движение и затухающий след.</summary>
    [Serializable]
    public sealed class StaggerStarsVisual
    {
        private const int MIN_COUNT = 1;
        private const int MAX_COUNT = 6;

        [Range(MIN_COUNT, MAX_COUNT)] [SerializeField] private int _count = 5;
        [Tooltip("Size of each gold cube in meters.")]
        [Min(0.005f)] [SerializeField] private float _cubeSize = 0.1f;
        [SerializeField] private Color _mainColor = new Color(1f, 0.82f, 0.14f, 1f);
        [FormerlySerializedAs("_borderColor")]
        [SerializeField] private Color _shadowColor = new Color(0.78f, 0.38f, 0.04f, 1f);
        [SerializeField] private Color _highlightColor = new Color(1f, 0.98f, 0.58f, 1f);
        [Tooltip("Gap from the visible top of the head to the orbit, in meters.")]
        [Min(0f)] [SerializeField] private float _gapAboveHead = 0.3f;
        [Min(0f)] [SerializeField] private float _orbitRadius = 0.55f;
        [SerializeField] private float _orbitDegreesPerSecond = 210f;
        [SerializeField] private float _spinDegreesPerSecond = -140f;
        [Min(0f)] [SerializeField] private float _bobHeight = 0.035f;
        [Min(0f)] [SerializeField] private float _bobCyclesPerSecond = 2f;
        [Tooltip("Opacity while the character is shown as an invisible ghost.")]
        [Range(0f, 1f)] [SerializeField] private float _invisibleAlpha = 0.25f;
        [Tooltip("How long the golden trail remains, in seconds.")]
        [Min(0.01f)] [SerializeField] private float _trailSeconds = 0.25f;
        [Min(0.001f)] [SerializeField] private float _trailWidth = 0.025f;
        [Range(0f, 1f)] [SerializeField] private float _trailOpacity = 0.7f;

        public int Count => Mathf.Clamp(_count, MIN_COUNT, MAX_COUNT);
        public float CubeSize => _cubeSize;
        public Color MainColor => _mainColor;
        public Color ShadowColor => _shadowColor;
        public Color HighlightColor => _highlightColor;
        public float GapAboveHead => _gapAboveHead;
        public float OrbitRadius => _orbitRadius;
        public float OrbitDegreesPerSecond => _orbitDegreesPerSecond;
        public float SpinDegreesPerSecond => _spinDegreesPerSecond;
        public float BobHeight => _bobHeight;
        public float BobCyclesPerSecond => _bobCyclesPerSecond;
        public float InvisibleAlpha => _invisibleAlpha;
        public float TrailSeconds => _trailSeconds;
        public float TrailWidth => _trailWidth;
        public float TrailOpacity => _trailOpacity;
    }
}
