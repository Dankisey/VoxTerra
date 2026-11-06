using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    public struct HumanoidPoseInput
    {
        public PoseClock Clock;
        public HumanoidActionInput Action;

        public Vector3 RootPosition;

        public Quaternion RootRotation;
        public bool NeedsOwnSmoothing;

        public float2 Look;

        public bool IsGrounded;

        public bool IsSwimming;

        public bool IsRunning;

        // The body faces an aim or a target of its own instead of turning to its travel direction.
        public bool HasOwnHeading;

        public ClimbState Climb;
        public GlideState Glide;

        public bool IsHeld;

        public bool IsThrown;

        public HandReach FreeHandReach;

        public MovementBody Shape;
        public bool IsStaggered;
        public bool IsDead;

        public bool HasBowAim;

        public float3 BowAimPoint;

        public ProjectileDefinition BowProjectile;

        public bool IsAirborne => IsGrounded == false;
    }
}
