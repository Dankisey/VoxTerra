using System;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Авторская форма удара в локальных координатах исполнителя.</summary>
    [Serializable]
    public sealed class CombatHitShapeDefinition
    {
        [SerializeField] private CombatHitShapeType _type;
        [SerializeField] private Vector3 _localPosition;
        [Min(0f)] [SerializeField] private float _radius;
        [Min(0f)] [SerializeField] private float _height;
        [Range(0f, 180f)] [SerializeField] private float _halfAngleDegrees;
        [SerializeField] private byte _zoneIndex;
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
