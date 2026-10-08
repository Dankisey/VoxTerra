using System;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Одна часть тела существа: меш, кость и как его на ней сдвинуть.</summary>
    /// <remarks>
    /// Выбора внешности у существ нет, поэтому ни номера для сети, ни слота. Смещение и поворот —
    /// в осях существа, в оси кости их переводит <c>BonePlacement</c>. Меш — ссылка: четыре стопы
    /// четвероногого делят один.
    /// </remarks>
    [Serializable]
    public sealed class CreaturePart
    {
        [Tooltip("Name for the inspector and for error messages. Does not affect the game.")]
        [SerializeField] private string _name;

        [Tooltip("Bone the part is attached to.")]
        [SerializeField] private CreatureBone _bone = CreatureBone.Hips;

        [Tooltip("Bone follows one bone. Fitted Humanoid Torso stretches one complete torso, including its belt and collar, between Hips and UpperChest.")]
        [SerializeField] private CreaturePartBinding _binding;

        [Tooltip("Mesh drawn for this part. Its colour comes from the vertex colour times the tint.")]
        [SerializeField] private Mesh _mesh;

        [Tooltip("Offset from the bone in the creature's own axes, in meters.")]
        [SerializeField] private Vector3 _offset;

        [Tooltip("Rotation relative to the bone in the creature's own axes, in degrees.")]
        [SerializeField] private Vector3 _rotation;

        [Tooltip("Colour the white voxels of the mesh are painted with. Brighter than white makes the part glow, like the eyes of the werewolf.")]
        [ColorUsage(false, true)]
        [SerializeField] private Color _tint = Color.white;

        public CreaturePart()
        {
        }

        public CreaturePart(string name, CreatureBone bone, Mesh mesh, Color tint)
        {
            _name = name;
            _bone = bone;
            _mesh = mesh;
            _tint = tint;
        }

        public string Name => _name;
        public CreatureBone Bone => _bone;
        public CreaturePartBinding Binding => _binding;
        public Mesh Mesh => _mesh;

        /// <summary>Смещение от кости в осях существа, метры.</summary>
        public Vector3 Offset => _offset;

        /// <summary>Поворот относительно позы покоя кости в осях существа, градусы.</summary>
        public Vector3 Rotation => _rotation;

        public Color Tint => _tint;

        public CreaturePart WithBinding(CreaturePartBinding binding)
        {
            _binding = binding;

            return this;
        }
    }
}
