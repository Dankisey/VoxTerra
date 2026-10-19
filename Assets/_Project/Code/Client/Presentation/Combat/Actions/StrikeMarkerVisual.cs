using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Как выглядит метка удара на земле: кольцо по краю объёма и заливка, растущая к удару.</summary>
    [Serializable]
    public sealed class StrikeMarkerVisual
    {
        [Tooltip("Colour of the ring cubes along the edge of the strike area. Alpha below one lets the ground through.")]
        [SerializeField] private Color _ringColor = new Color(1f, 0.35f, 0.15f, 0.85f);

        [Tooltip("Colour of the fill that grows from the middle until the blow lands.")]
        [SerializeField] private Color _fillColor = new Color(1f, 0.25f, 0.1f, 0.3f);

        [Tooltip("Size of one ring cube and of one fill tile, in meters.")]
        [Min(0.05f)] [SerializeField] private float _cubeSize = 0.25f;

        [Tooltip("Ring cubes per meter of the edge. More cubes close the gaps between them.")]
        [Min(0.5f)] [SerializeField] private float _ringCubesPerMeter = 2.5f;

        [Tooltip("Height of the marker above the feet of the attacker, in meters: lifts it out of the ground it stands on.")]
        [Min(0f)] [SerializeField] private float _lift = 0.03f;

        public Color RingColor => _ringColor;
        public Color FillColor => _fillColor;
        public float CubeSize => _cubeSize;
        public float RingCubesPerMeter => _ringCubesPerMeter;
        public float Lift => _lift;
    }
}
