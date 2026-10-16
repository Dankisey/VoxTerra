using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    /// <summary>В полёте стопы поджимаются под свои пояса.</summary>
    internal sealed class AirFootPlacement : FootPlacementScenario
    {
        private const int NO_LEG = -1;

        private readonly FootPlacementMemory _memory;
        private readonly FootPlacementConstraints _constraints;

        public AirFootPlacement(FootPlacementMemory memory, FootPlacementConstraints constraints)
            : base(memory)
        {
            _memory = memory;
            _constraints = constraints;
        }

        public override FootPlacementMode Mode => FootPlacementMode.Air;

        /// <remarks>В воздухе стопы поджимаются под таз сглаженно: на выпрямленных ногах прыжок выглядит висением.</remarks>
        public override void Advance(in FootPlacementFrame frame)
        {
            _memory.LeadingLedgeLeg = NO_LEG;
            _memory.WasAirborne = true;
            _memory.IsStoppingRecovery = false;

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                CharacterProportions body = frame.Pairs[FootLegIndices.PairOf(leg)].Body;
                float3 airTarget = FootPairPlacement.AirTargetOf(_memory.Pairs[FootLegIndices.PairOf(leg)].Hip, frame.Rotation, FootLegIndices.SideSignOf(leg) * body.StanceHalfWidth, body, frame.Settings);

                FootMotion.Chase(ref _memory.StateOf(leg), airTarget, frame.BodyYaw, frame.DeltaTime, frame.Settings.Legs.ChaseTimeConstant);
            }

            for (int leg = 0; leg < _memory.LegCount; leg++)
                FootMotion.ApplyPitch(ref _memory.StateOf(leg), frame.DeltaTime, frame.Settings);

            _constraints.ApplyConstraints(frame.Pairs, frame.Settings);
        }
    }
}
