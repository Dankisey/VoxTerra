using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    [Serializable]
    public sealed class CharacterPartPiece
    {
        [Tooltip("Name for the inspector and for error messages. Does not affect the game.")]
        [SerializeField] private string _name;

        [Tooltip("Bone this piece follows, such as one finger phalanx.")]
        [SerializeField] private CreatureBone _bone = CreatureBone.None;

        [Tooltip("Offset from the bone, in meters, in rig axes at rest.")]
        [SerializeField] private Vector3 _offset;

        [Tooltip("Mesh drawn for this piece, colored like its part.")]
        [SerializeField] private Mesh _mesh;

        [Tooltip("Claw: a small piece on the bone of a regular piece that grows to full size while the body acts. Its mesh pivot is the claw base.")]
        [SerializeField] private CharacterPieceKind _kind = CharacterPieceKind.Regular;

        public CharacterPartPiece()
        {
        }

        public CharacterPartPiece(string name, CreatureBone bone, Vector3 offset, Mesh mesh)
        {
            _name = name;
            _bone = bone;
            _offset = offset;
            _mesh = mesh;
        }

        public string Name => _name;

        public CreatureBone Bone => _bone;

        public Vector3 Offset => _offset;

        public Mesh Mesh => _mesh;

        public CharacterPieceKind Kind => _kind;

        public bool IsClaw => _kind == CharacterPieceKind.Claw;

        public CharacterPartPiece WithKind(CharacterPieceKind kind)
        {
            _kind = kind;

            return this;
        }
    }
}
