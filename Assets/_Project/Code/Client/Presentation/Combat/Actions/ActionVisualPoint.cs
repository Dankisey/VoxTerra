using System;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Точка на теле персонажа: кость и смещение от неё в осях персонажа.</summary>
    /// <remarks>
    /// Смещение в осях персонажа, а не кости: кисть и стопа в позе действия повёрнуты как угодно,
    /// и «на полметра вперёд» от их собственных осей уехало бы в сторону.
    /// </remarks>
    [Serializable]
    public sealed class ActionVisualPoint
    {
        [Tooltip("Bone the visual shows at.")]
        [SerializeField] private CreatureBone _bone = CreatureBone.RightHand;

        [Tooltip("Offset from the bone in meters, along the character: x to the right, y up, z forward.")]
        [SerializeField] private Vector3 _offset;

        public ActionVisualPoint()
        {
        }

        public ActionVisualPoint(CreatureBone bone, Vector3 offset)
        {
            _bone = bone;
            _offset = offset;
        }

        public CreatureBone Bone => _bone;
        public Vector3 Offset => _offset;
    }
}
