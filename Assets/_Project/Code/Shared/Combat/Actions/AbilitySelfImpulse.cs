using System;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Actions
{
    [Serializable]
    public sealed class AbilitySelfImpulse
    {
        [Tooltip("Push given to the caster itself, in meters per second. Zero means the ability does not move the caster.")]
        [Min(0f)] [SerializeField] private float _speed;

        [Tooltip("How much of the push goes upward, relative to its horizontal part. A leap needs about half, a back dash much less.")]
        [Range(0f, 2f)] [SerializeField] private float _liftShare;

        [Tooltip("Push the caster away from where they aim instead of towards it. This is what turns a leap into a back dash.")]
        [SerializeField] private bool _awayFromAim;

        public AbilitySelfImpulse()
        {
        }

        public AbilitySelfImpulse(float speed, float liftShare = 0f, bool awayFromAim = false)
        {
            _speed = speed;
            _liftShare = liftShare;
            _awayFromAim = awayFromAim;
        }

        public float Speed => _speed;

        public float LiftShare => _liftShare;

        public bool AwayFromAim => _awayFromAim;

        public float3 Of(float yaw, float pitch)
        {
            float3 horizontal = HorizontalAimOf(yaw, pitch);

            if (_awayFromAim)
                horizontal = -horizontal;

            float3 lift = new float3(0f, _speed * _liftShare, 0f);

            return horizontal * _speed + lift;
        }

        private float3 HorizontalAimOf(float yaw, float pitch)
        {
            float3 aim = default(LookDirection).Of(yaw, pitch);
            float3 horizontal = new float3(aim.x, 0f, aim.z);
            float length = math.length(horizontal);
            bool hasHorizontalPart = length > math.EPSILON;

            if (hasHorizontalPart == false)
                return new float3(0f, 0f, 1f);

            return horizontal / length;
        }
    }
}
