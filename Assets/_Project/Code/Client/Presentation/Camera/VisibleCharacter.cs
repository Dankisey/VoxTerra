using _Project.Code.Shared.Combat.Hitboxes;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Camera
{
    /// <summary>Боец под перекрестием таким, каким его видит игрок: номер, коробки попадания и где он нарисован.</summary>
    public readonly struct VisibleCharacter
    {
        public readonly uint NetworkId;
        public readonly BodyHitbox Hitbox;
        public readonly float3 Feet;
        public readonly quaternion Rotation;

        public VisibleCharacter(uint networkId, BodyHitbox hitbox, float3 feet, quaternion rotation)
        {
            NetworkId = networkId;
            Hitbox = hitbox;
            Feet = feet;
            Rotation = rotation;
        }
    }
}
