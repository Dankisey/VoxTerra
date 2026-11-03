using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    [Serializable]
    public sealed class PosePartKey
    {
        internal const string POINT_FIELD = nameof(_point);
        internal const string LEAN_DEGREES_FIELD = nameof(_leanDegrees);
        internal const string TWIST_DEGREES_FIELD = nameof(_twistDegrees);
        internal const string ROLL_DEGREES_FIELD = nameof(_rollDegrees);
        internal const string WEAPON_DIRECTION_FIELD = nameof(_weaponDirection);
        internal const string WEAPON_ROLL_DEGREES_FIELD = nameof(_weaponRollDegrees);
        internal const string HEIGHT_SHARE_FIELD = nameof(_heightShare);

        private const float MIN_DIRECTION_SQR_LENGTH = 1e-6f;
        private const float FULL_HEIGHT = 1f;

        [Tooltip("Where the part is, in meters at the natural character size. Read by the hips, the hands and the feet; what it is measured from is the space of the part.")]
        [SerializeField] private Vector3 _point;

        [Tooltip("Forward lean of the part, in degrees. Minus leans back. For a foot this is the toe: plus points it down.")]
        [SerializeField, Range(-90f, 90f)] private float _leanDegrees;

        [Tooltip("Turn of the part around the body, in degrees.")]
        [SerializeField, Range(-180f, 180f)] private float _twistDegrees;

        [Tooltip("Roll of the part around the body's forward axis, in degrees. Turns an empty hand palm down; plus rolls the top of the part to the left.")]
        [SerializeField, Range(-180f, 180f)] private float _rollDegrees;

        [Tooltip("Which way the held weapon points from the hand: the blade of a sword, the upper limb of a bow. Length is ignored.")]
        [SerializeField] private Vector3 _weaponDirection = Vector3.up;

        [Tooltip("Roll of the held weapon around its own length, in degrees.")]
        [SerializeField, Range(-180f, 180f)] private float _weaponRollDegrees;

        [Tooltip("Torso height as a share of its natural height. Below one shortens the spine and lowers the shoulders, so short arms reach the ground.")]
        [SerializeField, Range(0.5f, 1f)] private float _heightShare = FULL_HEIGHT;

        public PosePartKey()
        {
        }

        public PosePartKey(Vector3 point)
        {
            _point = point;
        }

        public Vector3 Point => _point;

        public float LeanDegrees => _leanDegrees;

        public float TwistDegrees => _twistDegrees;

        public float RollDegrees => _rollDegrees;

        public Vector3 WeaponDirection =>
            _weaponDirection.sqrMagnitude < MIN_DIRECTION_SQR_LENGTH ? Vector3.up : _weaponDirection.normalized;

        public float WeaponRollDegrees => _weaponRollDegrees;

        public float HeightShare => _heightShare;

        public PosePartKey WithLean(float degrees)
        {
            _leanDegrees = degrees;

            return this;
        }

        public PosePartKey WithTwist(float degrees)
        {
            _twistDegrees = degrees;

            return this;
        }

        public PosePartKey WithRoll(float degrees)
        {
            _rollDegrees = degrees;

            return this;
        }

        public PosePartKey WithWeapon(Vector3 direction, float rollDegrees)
        {
            _weaponDirection = direction;
            _weaponRollDegrees = rollDegrees;

            return this;
        }

        public PosePartKey WithHeightShare(float share)
        {
            _heightShare = share;

            return this;
        }
    }
}
