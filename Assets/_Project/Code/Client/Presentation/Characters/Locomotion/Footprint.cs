using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal readonly struct Footprint
    {
        public readonly float3 Position;
        public readonly float Yaw;

        public Footprint(float3 position, float yaw)
        {
            Position = position;
            Yaw = yaw;
        }
    }
}
