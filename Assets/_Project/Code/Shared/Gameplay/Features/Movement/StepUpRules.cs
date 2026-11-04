using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public sealed class StepUpRules
    {
        private const float TOUCH_DISTANCE = 0.05f;
        private const float WALL_SEARCH_STEP = 0.1f;
        private const float BLOCKED_TRAVEL = 0.001f;
        private const float MIN_RISE = 0.001f;

        private readonly LedgeFinder _ledgeFinder;
        private readonly MovementStep _movementStep;
        private readonly WaterDepth _waterDepth;

        public StepUpRules(LedgeFinder ledgeFinderDependency, MovementStep movementStepDependency, WaterDepth waterDepthDependency)
        {
            _ledgeFinder = ledgeFinderDependency;
            _movementStep = movementStepDependency;
            _waterDepth = waterDepthDependency;
        }

        // A move blocked by a ledge within step height runs again from the ledge top at the same horizontal speed; presentation smooths the visible rise.
        public bool MoveThroughVoxelsSteppingUp(
            IWorld world,
            MovementSettings settings,
            MovementBody body,
            StepUpFooting footing,
            ref float3 position,
            ref float3 velocity
        )
        {
            float3 start = position;
            float3 horizontalVelocity = new float3(velocity.x, 0f, velocity.z);
            _movementStep.MoveThroughVoxels(world, settings, body.Radius, body.Height, ref position, ref velocity);

            bool canStep = body.StepHeight > 0f && footing != StepUpFooting.None;

            if (canStep == false || _movementStep.HasMoveDirection(horizontalVelocity) == false)
                return false;

            float wantedTravel = math.length(horizontalVelocity) * SimulationTime.TICK_DELTA;
            float3 direction = math.normalize(horizontalVelocity);
            float travel = math.dot(position - start, direction);
            bool isBlocked = wantedTravel - travel > BLOCKED_TRAVEL;

            if (isBlocked == false)
                return false;

            MovementBody stepping = footing == StepUpFooting.Afloat ? WithShoreStepHeight(body, _waterDepth.Of(world, start)) : body;

            if (TryFindLedge(world, stepping, start, direction, TOUCH_DISTANCE + wantedTravel, out float ledgeTop) == false)
                return false;

            bool isRise = ledgeTop - start.y > MIN_RISE;
            bool isHigherThanAStepFromTheGround = footing == StepUpFooting.Falling && IsStepFromTheGround(world, body, start, ledgeTop) == false;

            if (isRise == false || isHigherThanAStepFromTheGround)
                return false;

            float3 raised = new float3(start.x, ledgeTop, start.z);
            float3 raisedVelocity = horizontalVelocity;
            _movementStep.MoveThroughVoxels(world, settings, body.Radius, body.Height, ref raised, ref raisedVelocity);
            bool hasGoneFarther = math.dot(raised - start, direction) > travel;

            if (hasGoneFarther == false)
                return false;

            position = raised;
            velocity = raisedVelocity;

            return true;
        }

        // A rising jump stays a jump; once it stops rising, a ledge within step height is walked onto instead of mantled.
        public bool CanStepFromAFall(bool isGrounded, float3 velocity, bool isSwimming)
        {
            bool isRising = velocity.y > 0f;

            return isGrounded == false && isRising == false && isSwimming == false;
        }

        // A ledge reached from a jump is a step only when the ground under the body is within a step below its top.
        public bool IsStepFromTheGround(IWorld world, MovementBody body, float3 feet, float ledgeTop)
        {
            float3 stepBase = new float3(feet.x, ledgeTop - body.StepHeight, feet.z);
            bool isGroundAtTheStepBase = default(VoxelBox).IsSupported(world, stepBase, body.Radius);
            bool isGroundAboveTheStepBase = default(VoxelBox).IsBlocked(world, stepBase, body.Radius, body.Height, out _, out _);

            return isGroundAtTheStepBase || isGroundAboveTheStepBase;
        }

        public StepUpFooting FootingOf(bool isGrounded, bool isAfloat, bool canStepFromAFall)
        {
            if (isGrounded)
                return StepUpFooting.Ground;

            if (isAfloat)
                return StepUpFooting.Afloat;

            return canStepFromAFall ? StepUpFooting.Falling : StepUpFooting.None;
        }

        private bool TryFindLedge(
            IWorld world,
            MovementBody body,
            float3 feet,
            float3 direction,
            float farthest,
            out float ledgeTop
        )
        {
            ledgeTop = feet.y;
            int probes = (int)math.ceil(math.max(farthest - TOUCH_DISTANCE, 0f) / WALL_SEARCH_STEP);

            for (int probe = 0; probe <= probes; probe++)
            {
                float distance = math.min(TOUCH_DISTANCE + probe * WALL_SEARCH_STEP, farthest);
                float3 ahead = feet + direction * distance;
                bool isWallAhead = default(VoxelBox).IsBlocked(world, ahead, body.Radius, body.Height, out _, out _);

                if (isWallAhead == false)
                    continue;

                return _ledgeFinder.TryFindAhead(world, feet, direction, distance, body.Radius, body.Height, body.StepHeight, out ledgeTop);
            }

            return false;
        }

        private MovementBody WithShoreStepHeight(MovementBody body, float waterDepth)
        {
            body.StepHeight += waterDepth;

            return body;
        }
    }
}
