using UnityEngine;
using _Project.Code.Client.Presentation.Combat;

namespace _Project.Code.Client.Presentation.Combat.Scatter
{
    public sealed class ScatterLaunch
    {
        public const int OUTWARD_SPEED_CHANNEL = 4;
        public const int UP_SPEED_CHANNEL = 5;
        public const int LIFETIME_CHANNEL = 6;
        public const int ANGLE_CHANNEL = 7;

        private const float FULL_TURN = Mathf.PI * 2f;
        private const float MIN_SIDEWAYS_SQR_LENGTH = 0.0001f;
        private readonly SeededFraction _seededFraction;

        public ScatterLaunch(SeededFraction seededFractionDependency)
        {
            _seededFraction = seededFractionDependency;
        }

        public Vector3 VelocityOf(Vector3 position, Vector3 center, uint seed, int index, VoxelScatterMotion motion)
        {
            Vector3 sideways = position - center;
            sideways.y = 0f;

            if (sideways.sqrMagnitude < MIN_SIDEWAYS_SQR_LENGTH)
            {
                float angle = _seededFraction.Of(seed, index, ANGLE_CHANNEL) * FULL_TURN;
                sideways = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            }

            float outwardSpeed = Mathf.Lerp(motion.MinOutwardSpeed, motion.MaxOutwardSpeed, _seededFraction.Of(seed, index, OUTWARD_SPEED_CHANNEL));
            float upSpeed = Mathf.Lerp(motion.MinUpSpeed, motion.MaxUpSpeed, _seededFraction.Of(seed, index, UP_SPEED_CHANNEL));

            return sideways.normalized * outwardSpeed + Vector3.up * upSpeed;
        }

        public float LifetimeOf(uint seed, int index, VoxelScatterMotion motion)
        {
            float lifetimeShare = _seededFraction.Of(seed, index, LIFETIME_CHANNEL);

            return motion.LifetimeSeconds - motion.LifetimeSpreadSeconds * lifetimeShare;
        }
    }
}
