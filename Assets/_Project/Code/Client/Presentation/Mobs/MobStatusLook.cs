using System;
using _Project.Code.Shared.Combat.Definitions;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    [Serializable]
    public sealed class MobStatusVisual
    {
        [SerializeField] private StatusDefinition _status;
        [SerializeField] private MobStatusLook _look;

        public MobStatusVisual(StatusDefinition status, MobStatusLook look)
        {
            _status = status;
            _look = look;
        }

        public ushort StatusId => CombatDefinition.IdOf(_status);
        public MobStatusLook Look => _look;
    }

    /// <summary>Цвет тела и редкие восходящие кубики на срок статуса.</summary>
    [Serializable]
    public sealed class MobStatusLook
    {
        [Tooltip("Colour mixed into the body while the status lasts.")]
        [SerializeField] private Color _color = new Color(1f, 0.12f, 0.06f, 1f);

        [Range(0f, 1f)] [SerializeField] private float _bodyBlend = 0.35f;

        [Tooltip("Number of upward sparks alive at once.")]
        [Range(1, 12)] [SerializeField] private int _sparkCount = 4;

        [Min(0.005f)] [SerializeField] private float _sparkSize = 0.055f;
        [Min(0.05f)] [SerializeField] private float _sparkLifetimeSeconds = 0.9f;
        [Min(0f)] [SerializeField] private float _sparkRiseSpeed = 1.2f;

        public Color Color => _color;
        public float BodyBlend => _bodyBlend;
        public int SparkCount => _sparkCount;
        public float SparkSize => _sparkSize;
        public float SparkLifetimeSeconds => _sparkLifetimeSeconds;
        public float SparkRiseSpeed => _sparkRiseSpeed;
    }

    /// <summary>Цвет тела начиная с указанной боевой фазы.</summary>
    [Serializable]
    public sealed class MobPhaseLook
    {
        [Min(1)] [SerializeField] private byte _firstPhase = 1;
        [SerializeField] private Color _color = new Color(1f, 0.12f, 0.06f, 1f);
        [Range(0f, 1f)] [SerializeField] private float _bodyBlend = 0.35f;

        public byte FirstPhase => _firstPhase;
        public Color Color => _color;
        public float BodyBlend => _bodyBlend;
    }
}
