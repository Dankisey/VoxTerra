using System;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Из чего собрана область зоны и как она живёт на экране.</summary>
    [Serializable]
    public sealed class ZoneVisual
    {
        private const float DEFAULT_CUBE_SIZE = 0.35f;
        private const int DEFAULT_CUBE_COUNT = 24;

        [Tooltip("Zone from the combat catalog this look belongs to.")]
        [SerializeField] private ZoneDefinition _zone;

        [Tooltip("Name for the inspector and for error messages. Does not affect the game.")]
        [SerializeField] private string _name;

        [Tooltip("Cloud fills the whole volume of the zone; ring marks its border on the ground.")]
        [SerializeField] private ZoneVisualShape _shape;

        [Tooltip("Colour and transparency of the area. Alpha below one lets the world through.")]
        [SerializeField] private Color _color = Color.white;

        [Tooltip("Size of one cube in meters.")]
        [Min(0.02f)] [SerializeField] private float _cubeSize = DEFAULT_CUBE_SIZE;

        [Tooltip("How many cubes the area is built from.")]
        [Range(1, 64)] [SerializeField] private int _cubeCount = DEFAULT_CUBE_COUNT;

        [Tooltip("How fast the whole area turns around its own axis, in degrees per second. Zero stands still.")]
        [SerializeField] private float _spinDegreesPerSecond;

        [Tooltip("How fast the area drifts upward, in meters per second. Smoke rises, a trap does not.")]
        [SerializeField] private float _riseMetersPerSecond;

        [Tooltip("Share of the lifetime spent fading out at the end. Zero disappears at once.")]
        [Range(0f, 1f)] [SerializeField] private float _fadeShare = 0.3f;

        [Tooltip("Model left lying in the middle of the area, like the body of a trap. Optional.")]
        [SerializeField] private Mesh _propMesh;

        public ZoneVisual()
        {
        }

        public ZoneVisual(
            ZoneDefinition zone,
            string name,
            ZoneVisualShape shape,
            Color color,
            float cubeSize,
            int cubeCount,
            float spinDegreesPerSecond,
            float riseMetersPerSecond,
            float fadeShare,
            Mesh propMesh = null
        )
        {
            _zone = zone;
            _name = name;
            _shape = shape;
            _color = color;
            _cubeSize = cubeSize;
            _cubeCount = cubeCount;
            _spinDegreesPerSecond = spinDegreesPerSecond;
            _riseMetersPerSecond = riseMetersPerSecond;
            _fadeShare = fadeShare;
            _propMesh = propMesh;
        }

        /// <summary>Ключ поиска: сообщение приносит номер зоны, а не ссылку.</summary>
        public ushort ZoneId => CombatDefinition.IdOf(_zone);

        public string Name => _name;
        public ZoneVisualShape Shape => _shape;
        public Color Color => _color;
        public float CubeSize => _cubeSize;
        public int CubeCount => _cubeCount;
        public float SpinDegreesPerSecond => _spinDegreesPerSecond;
        public float RiseMetersPerSecond => _riseMetersPerSecond;
        public float FadeShare => _fadeShare;

        /// <summary>Предмет в середине области — у ловушки её шайба.</summary>
        /// <remarks>Принадлежит области, а не снаряду: снаряд к этому моменту уже уничтожен, а шайба лежит, пока жива зона.</remarks>
        public Mesh PropMesh => _propMesh;
    }
}
