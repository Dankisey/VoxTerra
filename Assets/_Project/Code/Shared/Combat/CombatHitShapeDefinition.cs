using System;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Авторская форма удара в локальных координатах исполнителя.</summary>
    [Serializable]
    public sealed class CombatHitShapeDefinition
    {
        [Tooltip("Shape of the volume: a sphere, a box, or a sector opening along the facing direction.")]
        [SerializeField] private CombatHitShapeType _type;

        [Tooltip("Where the volume sits relative to the feet of the attacker, before the body rotation is applied.")]
        [SerializeField] private Vector3 _localPosition;

        [Tooltip("Reach of the volume in meters. Must match how far the weapon actually travels: shorter and the blade passes through the target, longer and thin air deals damage.")]
        [Min(0f)] [SerializeField] private float _radius;

        [Tooltip("Height of the volume in meters.")]
        [Min(0f)] [SerializeField] private float _height;

        [Range(0f, 180f)] [Tooltip("Half the opening angle of a sector, in degrees. Ignored by the other shapes.")]
        [SerializeField] private float _halfAngleDegrees;

        [Tooltip("Which hit zone of the target this volume belongs to. Zones are for later: right now every target has one.")]
        [SerializeField] private byte _zoneIndex;

        [Tooltip("Multiplies the damage of everything that lands through this volume.")]
        [Min(0f)] [SerializeField] private float _damageMultiplier = 1f;

        public CombatHitShapeType Type => _type;
        public Vector3 LocalPosition => _localPosition;
        public float Radius => _radius;
        public float Height => _height;
        public float HalfAngleDegrees => _halfAngleDegrees;
        public byte ZoneIndex => _zoneIndex;
        public float DamageMultiplier => _damageMultiplier;

        public CombatHitShapeDefinition()
        {
        }

        public CombatHitShapeDefinition(
            CombatHitShapeType type,
            Vector3 localPosition,
            float radius,
            float height,
            float halfAngleDegrees,
            byte zoneIndex,
            float damageMultiplier)
        {
            _type = type;
            _localPosition = localPosition;
            _radius = radius;
            _height = height;
            _halfAngleDegrees = halfAngleDegrees;
            _zoneIndex = zoneIndex;
            _damageMultiplier = damageMultiplier;
        }

        public CombatHitShape ToWorld(Unity.Mathematics.float3 origin, float yaw)
        {
            Unity.Mathematics.float3 local = new Unity.Mathematics.float3(_localPosition.x, _localPosition.y, _localPosition.z);
            Unity.Mathematics.float3 position = origin + Unity.Mathematics.math.mul(Unity.Mathematics.quaternion.RotateY(yaw), local);

            return new CombatHitShape(
                _type,
                position,
                yaw,
                _radius,
                _height,
                Unity.Mathematics.math.radians(_halfAngleDegrees),
                _zoneIndex,
                _damageMultiplier);
        }
    }
}
