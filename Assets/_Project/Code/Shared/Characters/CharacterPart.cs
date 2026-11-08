using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    [Serializable]
    public sealed class CharacterPart
    {
        [Tooltip("Stable number this part is known by on the wire. Set once and never changed.")]
        [SerializeField] private byte _id;

        [Tooltip("Name for the inspector and for error messages. Does not affect the game.")]
        [SerializeField] private string _name;

        [Tooltip("Which slot of the body this part fills.")]
        [SerializeField] private CharacterSlot _slot;

        [Tooltip("Bone the part is attached to.")]
        [SerializeField] private CreatureBone _bone = CreatureBone.Hips;

        [Tooltip("Offset from the bone, in meters.")]
        [SerializeField] private Vector3 _offset;

        [Tooltip("Rotation relative to the bone, in degrees.")]
        [SerializeField] private Vector3 _rotation;

        [Tooltip("Mesh drawn for this part. Its colour comes from the vertex colour.")]
        [SerializeField] private Mesh _mesh;

        [Tooltip("Extra pieces of this part that follow their own bones, such as finger phalanges of a hand.")]
        [SerializeField] private CharacterPartPiece[] _pieces = new CharacterPartPiece[0];

        [Tooltip("Hand only: extra turn of the thumb root in its own axes, in degrees, added on top of every hand shape.")]
        [SerializeField] private Vector3 _thumbTurn;

        public CharacterPart()
        {
        }

        public CharacterPart(
            byte id,
            string name,
            CharacterSlot slot,
            CreatureBone bone,
            Vector3 offset,
            Vector3 rotation,
            Mesh mesh
        )
        {
            _id = id;
            _name = name;
            _slot = slot;
            _bone = bone;
            _offset = offset;
            _rotation = rotation;
            _mesh = mesh;
        }

        public byte Id => _id;

        public string Name => _name;

        public CharacterSlot Slot => _slot;

        public CreatureBone Bone => _bone;

        public Vector3 Offset => _offset;

        public Vector3 Rotation => _rotation;

        public Mesh Mesh => _mesh;

        public CharacterPartPiece[] Pieces => _pieces;

        public Vector3 ThumbTurn => _thumbTurn;

        public CharacterPart WithPieces(CharacterPartPiece[] pieces)
        {
            _pieces = pieces;

            return this;
        }

        public CharacterPart WithThumbTurn(Vector3 thumbTurn)
        {
            _thumbTurn = thumbTurn;

            return this;
        }
    }
}
