using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Combat.Projectiles
{
    public readonly struct BodyRestPlacement
    {
        public readonly float3 Tip;
        public readonly float3 Direction;
        public readonly float RollDegrees;

        public readonly float3 Entry;

        public readonly float Depth;

        public BodyRestPlacement(float3 tip, float3 direction, float rollDegrees, float3 entry, float depth)
        {
            Tip = tip;
            Direction = direction;
            RollDegrees = rollDegrees;
            Entry = entry;
            Depth = depth;
        }
    }
}
