using System;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    /// <summary>Место куска на скелете: кость, смещение и поворот в осях персонажа.</summary>
    /// <remarks>
    /// В оси кости их переводит <c>BonePlacement</c> по позе покоя. Невидимое место остаётся записью:
    /// у стрелы на тетиве видно только одно из двух.
    /// </remarks>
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

        /// <summary>Смещение от кости в осях персонажа, метры.</summary>
        public Vector3 Offset => _offset;

        /// <summary>Поворот относительно позы покоя в осях персонажа, градусы.</summary>
        public Vector3 Rotation => _rotation;
    }
}
