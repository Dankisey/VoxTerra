using Entitas;
using Entitas.CodeGeneration.Attributes;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    [Game, Replicated]
    public sealed class VelocityComponent : IComponent
    {
        public float3 Value;
    }

    [Game]
    public sealed class DirectionComponent : IComponent
    {
        public float3 Value;
    }

    [Game, Replicated]
    public sealed class JumpSpeedComponent : IComponent
    {
        public float Value;
    }

    [Game, Replicated]
    public sealed class CapsuleShapeComponent : IComponent
    {
        public float Radius;
        public float Height;
    }

    [Game]
    public sealed class PersonalSpaceComponent : IComponent
    {
        public float Value;
    }

    [Game]
    public sealed class TurnSpeedLimitComponent : IComponent
    {
        public float Value;
    }

    [Game]
    public sealed class FlightComponent : IComponent
    {
        public float TargetHeight;
        public float VerticalSpeed;
        public float VerticalAcceleration;
    }

    [Game, Replicated]
    public sealed class StepHeightComponent : IComponent
    {
        public float Value;
    }

    [Game, Replicated]
    public sealed class ClimbComponent : IComponent
    {
        public ClimbState Value;
    }

    [Game, Replicated]
    public sealed class GlideComponent : IComponent
    {
        public GlideState Value;
    }

    [Game, Replicated]
    public sealed class GroundedComponent : IComponent
    {
    }

    [Game]
    public sealed class SwimmerComponent : IComponent
    {
    }

    [Game, Replicated]
    public sealed class SwimmingComponent : IComponent
    {
    }

    [Game, Replicated]
    public sealed class RunningComponent : IComponent
    {
    }

    [Game]
    public sealed class JumpSelfRequestComponent : IComponent
    {
    }
}
