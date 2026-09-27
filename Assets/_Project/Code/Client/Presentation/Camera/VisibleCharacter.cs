using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Camera
{
    /// <summary>Чужой персонаж там, где он нарисован на экране, и его коробка.</summary>
    public readonly struct VisibleCharacter
    {
        public readonly uint NetworkId;
        public readonly float3 Feet;
        public readonly float Radius;
        public readonly float Height;

        public VisibleCharacter(uint networkId, float3 feet, float radius, float height)
        {
            NetworkId = networkId;
            Feet = feet;
            Radius = radius;
            Height = height;
        }
    }
}
