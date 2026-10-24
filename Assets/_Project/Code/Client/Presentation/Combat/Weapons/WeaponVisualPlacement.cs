using System;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    [Serializable]
    public sealed class WeaponVisualPlacement
    {
        [Tooltip("Whether the piece is drawn at all in this state.")]
        [SerializeField] private bool _isVisible;

        [Tooltip("Bone the piece hangs from in this state.")]
        [SerializeField] private CreatureBone _bone = CreatureBone.Hips;

        [Tooltip("Offset from the bone, in meters.")]
        [SerializeField] private Vector3 _offset;

        [Tooltip("Rotation relative to the bone, in degrees.")]
        [SerializeField] private Vector3 _rotation;

        public WeaponVisualPlacement()
        {
        }

        public WeaponVisualPlacement(bool isVisible, CreatureBone bone, Vector3 offset, Vector3 rotation)
        {
            _isVisible = isVisible;
            _bone = bone;
            _offset = offset;
            _rotation = rotation;
        }

        public bool IsVisible => _isVisible;
        public CreatureBone Bone => _bone;

        public Vector3 Offset => _offset;

        public Vector3 Rotation => _rotation;
    }
}
