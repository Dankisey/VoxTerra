using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;
using _Project.Code.Client.Presentation.Characters.Actions;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal sealed class AirFootPlacement : FootPlacementScenario
    {
        private const int NO_LEG = -1;

        private readonly FootPlacementMemory _memory;
        private readonly FootPlacementConstraints _constraints;
        private readonly FootLegIndices _footLegIndices;
        private readonly FootMotion _footMotion;
        private readonly FootPairTargets _footPairTargets;

        public AirFootPlacement(FootPlacementMemory memory, FootPlacementConstraints constraints,
            FootLegIndices footLegIndicesDependency,
            FootMotion footMotionDependency,
            FootPairTargets footPairTargetsDependency,
            BonePlacement bonePlacementDependency,
            DodgePose dodgePoseDependency
        )
            : base(memory, bonePlacementDependency, dodgePoseDependency)
        {
            _footLegIndices = footLegIndicesDependency;
            _footMotion = footMotionDependency;
            _footPairTargets = footPairTargetsDependency;
            _memory = memory;
            _constraints = constraints;
        }

        public override FootPlacementMode Mode => FootPlacementMode.Air;

        public override void Advance(in FootPlacementFrame frame)
        {
            bool isTakingOff = _memory.WasAirborne == false;

            if (isTakingOff)
                _constraints.RememberTakeoffLegs(frame.Pairs);
            else
                _memory.SecondsSinceTakeoff += frame.DeltaTime;

            _memory.LeadingLedgeLeg = NO_LEG;
            _memory.WasAirborne = true;
            _memory.IsStoppingRecovery = false;

            float releaseShare = math.saturate(_memory.SecondsSinceTakeoff / frame.Settings.Legs.AirStrideReleaseSeconds);
            float heldStrideShare = 1f - math.smoothstep(0f, 1f, releaseShare);
            float chaseTimeConstant = frame.Settings.Legs.ChaseTimeConstant;

            // A smoothed chase trails a moving target by speed times its time constant; leading by that keeps feet under the hips.
            float3 chaseLead = new float3(_memory.BodyVelocity.x, 0f, _memory.BodyVelocity.z) * chaseTimeConstant;

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                CharacterProportions body = frame.Pairs[_footLegIndices.PairOf(leg)].Body;
                float sideOffset = _footLegIndices.SideSignOf(leg) * body.StanceHalfWidth;
                float forwardOffset = _memory.StateOf(leg).TakeoffForward * heldStrideShare;
                float3 airTarget = _footPairTargets.AirTargetOf(_memory.Pairs[_footLegIndices.PairOf(leg)].Hip, frame.Rotation,
                    sideOffset, forwardOffset, body, frame.Settings);
                _footMotion.Chase(ref _memory.StateOf(leg), airTarget + chaseLead, frame.BodyYaw, frame.DeltaTime, chaseTimeConstant);
            }

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _footMotion.ApplyPitch(ref _memory.StateOf(leg), _memory.PitchFrameOf(leg, frame), frame.DeltaTime, frame.Settings);

            _constraints.ApplyConstraints(frame.Pairs, frame.Settings);
            _constraints.KeepWithinStandingLegs(frame.Pairs, frame.Settings);
        }
    }
}
