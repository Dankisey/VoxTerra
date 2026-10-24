using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public readonly struct ProjectileLaunch
    {
        public readonly float3 Position;
        public readonly float3 Velocity;

        public ProjectileLaunch(float3 position, float3 velocity)
        {
            Position = position;
            Velocity = velocity;
        }
    }
    }
