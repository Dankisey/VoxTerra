using System;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>
    /// Одна часть тела существа: меш, кость, к которой он крепится, и как его на ней сдвинуть.
    /// </summary>
    /// <remarks>
    /// У существ нет выбора внешности — один вид, один набор частей, — поэтому здесь нет ни
    /// номера для сети, ни слота. Смещение и поворот заданы в осях существа (Y вверх, Z вперёд),
    /// как у частей персонажа: в оси кости их переводит <c>BonePlacement</c>.
    ///
    /// Одна и та же часть может висеть на нескольких костях — у четвероногого четыре одинаковые
    /// стопы, — поэтому меш здесь ссылка, а не владение.
    /// </remarks>
    [Serializable]
    public sealed class CreaturePart
    {
        [Tooltip("Name for the inspector and for error messages. Does not affect the game.")]
        [SerializeField] private string _name;

        [Tooltip("Bone the part is attached to.")]
        [SerializeField] private CreatureBone _bone = CreatureBone.Hips;

        [Tooltip("Mesh drawn for this part. Its colour comes from the vertex colour times the tint.")]
        [SerializeField] private Mesh _mesh;

        [Tooltip("Offset from the bone in the creature's own axes, in meters.")]
        [SerializeField] private Vector3 _offset;

        [Tooltip("Rotation relative to the bone in the creature's own axes, in degrees.")]
        [SerializeField] private Vector3 _rotation;

        [Tooltip("Colour the white voxels of the mesh are painted with.")]
        [SerializeField] private Color _tint = Color.white;

        public string Name => _name;

        public CreatureBone Bone => _bone;

        public Mesh Mesh => _mesh;

        /// <summary>Смещение от кости в осях существа, метры.</summary>
        public Vector3 Offset => _offset;

        /// <summary>Поворот относительно позы покоя кости в осях существа, градусы.</summary>
        public Vector3 Rotation => _rotation;

        public Color Tint => _tint;
    }
}
