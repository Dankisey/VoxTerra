using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Hands
{
    [Serializable]
    public sealed class HandShapeAngles
    {
        [Tooltip("Index finger bend at its three joints, from the palm out, in degrees. Positive curls toward the palm.")]
        [SerializeField] private Vector3 _index;

        [Tooltip("Middle finger bend at its three joints, from the palm out, in degrees. Positive curls toward the palm.")]
        [SerializeField] private Vector3 _middle;

        [Tooltip("Little finger bend at its three joints, from the palm out, in degrees. Positive curls toward the palm.")]
        [SerializeField] private Vector3 _little;

        [Tooltip("Thumb in degrees: x swings it forward from the palm edge, y turns it in toward the palm, z bends its tip.")]
        [SerializeField] private Vector3 _thumb;

        public HandShapeAngles()
        {
        }

        public HandShapeAngles(Vector3 index, Vector3 middle, Vector3 little, Vector3 thumb)
        {
            _index = index;
            _middle = middle;
            _little = little;
            _thumb = thumb;
        }

        public Vector3 Index => _index;

        public Vector3 Middle => _middle;

        public Vector3 Little => _little;

        public Vector3 Thumb => _thumb;
    }
}
