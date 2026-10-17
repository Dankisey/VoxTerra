using System;
using _Project.Code.Shared.Combat.Targeting;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    /// <summary>Авторская форма удара в локальных координатах исполнителя.</summary>
    [Serializable]
    public sealed class CombatHitShapeDefinition
    {
        private const float NEUTRAL_DAMAGE_MULTIPLIER = 1f;
        private const float HALF = 0.5f;

        [Tooltip("Shape of the volume: a sphere, a vertical capsule, a sector opening along the facing direction, or a box turned with the body.")]
        [SerializeField] private CombatHitShapeType _type;

        [Tooltip("Where the volume sits relative to the feet of the attacker, before the body rotation is applied. For a box this is its middle.")]
        [SerializeField] private Vector3 _localPosition;

        [Tooltip("Reach of the volume in meters. Must match how far the weapon actually travels: shorter and the blade passes through the target, longer and thin air deals damage.")]
        [Min(0f)] [SerializeField] private float _radius;

        [Tooltip("Height of the volume in meters.")]
        [Min(0f)] [SerializeField] private float _height;

        [Tooltip("Full width, height and length of a box, in meters, in body axes: X right, Y up, Z forward. Ignored by the other shapes.")]
        [SerializeField] private Vector3 _boxSize;

        [Range(0f, 180f)] [Tooltip("Half the opening angle of a sector, in degrees. Ignored by the other shapes.")]
        [SerializeField] private float _halfAngleDegrees;

        [Tooltip("Which hit zone of the target this volume belongs to. Zones are for later: right now every target has one.")]
        [SerializeField] private byte _zoneIndex;

        [Tooltip("Multiplies the damage of everything that lands through this volume.")]
        [Min(0f)] [SerializeField] private float _damageMultiplier = NEUTRAL_DAMAGE_MULTIPLIER;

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
            float damageMultiplier
        )
        {
            _type = type;
            _localPosition = localPosition;
            _radius = radius;
            _height = height;
            _halfAngleDegrees = halfAngleDegrees;
            _zoneIndex = zoneIndex;
            _damageMultiplier = damageMultiplier;
        }

        /// <summary>Коробка удара: середина и полный размер в осях тела. Для авторинга и тестов.</summary>
        public static CombatHitShapeDefinition Box(Vector3 center, Vector3 size, float damageMultiplier)
        {
            return new CombatHitShapeDefinition(CombatHitShapeType.YawBox, center, 0f, 0f, 0f, 0, damageMultiplier)
            {
                _boxSize = size
            };
        }

        public CombatHitShapeType Type => _type;
        public Vector3 LocalPosition => _localPosition;
        public float Radius => _radius;
        public float Height => _height;
        public float HalfAngleDegrees => _halfAngleDegrees;
        public Vector3 BoxSize => _boxSize;
        public byte ZoneIndex => _zoneIndex;
        public float DamageMultiplier => _damageMultiplier;

        /// <summary>Ставит фигуру в мир: от ступней исполнителя, повёрнутую по его курсу.</summary>
        public CombatHitShape ToWorld(float3 origin, float yaw)
        {
            float3 localPosition = new float3(_localPosition.x, _localPosition.y, _localPosition.z);
            quaternion bodyRotation = quaternion.RotateY(yaw);
            float3 position = origin + math.mul(bodyRotation, localPosition);
            float halfAngleRadians = math.radians(_halfAngleDegrees);

            if (_type == CombatHitShapeType.YawBox)
                return CombatHitShape.YawBox(position, yaw, (float3)_boxSize * HALF, _zoneIndex, _damageMultiplier);

            return new CombatHitShape(
                _type,
                position,
                yaw,
                _radius,
                _height,
                halfAngleRadians,
                _zoneIndex,
                _damageMultiplier
            );
        }
    }
}
