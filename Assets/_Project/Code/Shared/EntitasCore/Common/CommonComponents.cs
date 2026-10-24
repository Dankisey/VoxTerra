using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Net.Input;
using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.EntitasCore.Common
{
    [Game]
    public sealed class NetworkIdComponent : IComponent
    {
        [PrimaryEntityIndex] public uint Value;
    }

    [Game, Unique]
    public sealed class NextNetworkIdComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class OwnerConnectionIdComponent : IComponent
    {
        [PrimaryEntityIndex] public int Value;
    }

    [Game]
    public sealed class PositionComponent : IComponent
    {
        public float3 Value;
    }

    [Game]
    public sealed class RotationComponent : IComponent
    {
        public quaternion Value;
    }

    // Unwrapped yaw preserves turn direction beyond half a revolution.
    [Game]
    public sealed class BodyYawComponent : IComponent
    {
        public float Value;
    }

    [Game]
    public sealed class InputComponent : IComponent
    {
        public InputCommand Value;
    }

    // Yaw and pitch of the latest real command, for observers' head and aim poses.
    [Game, Replicated]
    public sealed class LookComponent : IComponent
    {
        public float2 Value;
    }

    [Game, Replicated]
    public sealed class PlayerComponent : IComponent
    {
    }

    [Game, Replicated]
    public sealed class AppearanceComponent : IComponent
    {
        public AppearanceSet Value;
    }

    [Game]
    public sealed class LocalPlayerComponent : IComponent
    {
    }

    // Skip normal movement to avoid applying prediction twice; capsule separation still includes this body.
    [Game]
    public sealed class PredictedMovementComponent : IComponent
    {
    }

    [Game]
    public sealed class ClientMirrorComponent : IComponent
    {
    }
}
