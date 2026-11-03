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
                _constraints.RememberTakeoffStretch(frame.Pairs);
            else
                _memory.SecondsSinceTakeoff += frame.DeltaTime;

            _memory.LeadingLedgeLeg = NO_LEG;
            _memory.WasAirborne = true;
            _memory.IsStoppingRecovery = false;

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                CharacterProportions body = frame.Pairs[_footLegIndices.PairOf(leg)].Body;
                float3 airTarget = _footPairTargets.AirTargetOf(_memory.Pairs[_footLegIndices.PairOf(leg)].Hip, frame.Rotation,
                    _footLegIndices.SideSignOf(leg) * body.StanceHalfWidth, body, frame.Settings);
                _footMotion.Chase(ref _memory.StateOf(leg), airTarget, frame.BodyYaw, frame.DeltaTime, frame.Settings.Legs.ChaseTimeConstant);
            }

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _footMotion.ApplyPitch(ref _memory.StateOf(leg), frame.DeltaTime, frame.Settings);

            _constraints.ApplyConstraints(frame.Pairs, frame.Settings);
            _constraints.KeepWithinStandingLegs(frame.Pairs, frame.Settings);
        }
    }
}
