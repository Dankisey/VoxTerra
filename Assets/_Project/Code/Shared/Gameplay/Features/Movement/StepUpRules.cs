using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public sealed class StepUpRules
    {
        private const float TOUCH_DISTANCE = 0.05f;

        private const float WALL_SEARCH_STEP = 0.1f;
        private readonly LedgeFinder _ledgeFinder;
        private readonly MovementStep _movementStep;
        private readonly WaterDepth _waterDepth;

        public StepUpRules(LedgeFinder ledgeFinderDependency, MovementStep movementStepDependency, WaterDepth waterDepthDependency)
        {
            _ledgeFinder = ledgeFinderDependency;
            _movementStep = movementStepDependency;
            _waterDepth = waterDepthDependency;
        }

        public bool TryRise(
            IWorld world,
            MovementBody body,
            float3 feet,
            float horizontalSpeed,
            float3 wantedDirection,
            bool isGrounded,
            bool isAfloat,
            float3 currentStep,
            out float3 stepDirection,
            out float riseSpeed
        )
        {
            stepDirection = float3.zero;
            riseSpeed = 0f;

            if (body.StepHeight <= 0f)
                return false;

            bool isSteppingUp = math.lengthsq(currentStep) > 0f;
            float waterDepth = _waterDepth.Of(world, feet);

            if (isSteppingUp)
            {
                MovementBody fromSurface = WithShoreStepHeight(body, waterDepth);

                return TryContinue(world, fromSurface, feet, horizontalSpeed, isGrounded, currentStep, out stepDirection, out riseSpeed);
            }

            float3 flatWanted = new float3(wantedDirection.x, 0f, wantedDirection.z);
            bool canStart = (isGrounded || isAfloat) && _movementStep.HasMoveDirection(flatWanted);

            if (canStart == false)
                return false;

            float3 towardStep = flatWanted / math.length(flatWanted);

            MovementBody starting = isAfloat ? WithShoreStepHeight(body, waterDepth) : body;

            return TryStart(world, starting, feet, horizontalSpeed, towardStep, out stepDirection, out riseSpeed);
        }

        public float3 WithoutLeftoverRise(float3 velocity)
        {
            return new float3(velocity.x, 0f, velocity.z);
        }

        private bool TryStart(
            IWorld world,
            MovementBody body,
            float3 feet,
            float horizontalSpeed,
            float3 towardStep,
            out float3 stepDirection,
            out float riseSpeed
        )
        {
            stepDirection = float3.zero;
            riseSpeed = 0f;
            float farthestStart = StartDistanceOf(body, horizontalSpeed, body.StepHeight);

            if (TryFindLedge(world, body, feet, towardStep, farthestStart, out float wallDistance, out float ledgeTop) == false)
                return false;

            bool isTimeToRise = wallDistance <= StartDistanceOf(body, horizontalSpeed, ledgeTop - feet.y);

            if (isTimeToRise == false)
                return false;

            stepDirection = towardStep;
            riseSpeed = RiseSpeedTo(ledgeTop, feet, body);

            return true;
        }

        private bool TryContinue(
            IWorld world,
            MovementBody body,
            float3 feet,
            float horizontalSpeed,
            bool isGrounded,
            float3 currentStep,
            out float3 stepDirection,
            out float riseSpeed
        )
        {
            stepDirection = float3.zero;
            riseSpeed = 0f;

            if (isGrounded)
                return false;

            stepDirection = currentStep;
            float farthestWall = StartDistanceOf(body, horizontalSpeed, body.StepHeight);

            if (TryFindLedge(world, body, feet, currentStep, farthestWall, out _, out float ledgeTop))
            {
                riseSpeed = RiseSpeedTo(ledgeTop, feet, body);

                return true;
            }

            float3 nextFeet = feet + currentStep * (horizontalSpeed * SimulationTime.TICK_DELTA);
            bool isFreeAhead = default(VoxelBox).IsBlocked(world, nextFeet, body.Radius, body.Height, out _, out _) == false;
            bool isAboutToStand = isFreeAhead && default(VoxelBox).IsSupported(world, nextFeet, body.Radius);

            if (isAboutToStand)
                return true;

            stepDirection = float3.zero;

            return false;
        }

        private float StartDistanceOf(MovementBody body, float horizontalSpeed, float rise)
        {
            float riseSeconds = rise / body.StepSpeed + SimulationTime.TICK_DELTA;

            return TOUCH_DISTANCE + horizontalSpeed * riseSeconds;
        }

        private bool TryFindLedge(
            IWorld world,
            MovementBody body,
            float3 feet,
            float3 direction,
            float farthest,
            out float wallDistance,
            out float ledgeTop
        )
        {
            wallDistance = 0f;
            ledgeTop = feet.y;
            int probes = (int)math.ceil(math.max(farthest - TOUCH_DISTANCE, 0f) / WALL_SEARCH_STEP);

            for (int probe = 0; probe <= probes; probe++)
            {
                float distance = math.min(TOUCH_DISTANCE + probe * WALL_SEARCH_STEP, farthest);
                float3 ahead = feet + direction * distance;
                bool isWallAhead = default(VoxelBox).IsBlocked(world, ahead, body.Radius, body.Height, out _, out _);

                if (isWallAhead == false)
                    continue;

                wallDistance = distance;

                return _ledgeFinder.TryFindAhead(world, feet, direction, distance, body.Radius, body.Height, body.StepHeight, out ledgeTop);
            }

            return false;
        }

        private float RiseSpeedTo(float ledgeTop, float3 feet, MovementBody body)
        {
            float speedToTop = (ledgeTop - feet.y) / SimulationTime.TICK_DELTA;

            return math.clamp(speedToTop, 0f, body.StepSpeed);
        }

        private MovementBody WithShoreStepHeight(MovementBody body, float waterDepth)
        {
            body.StepHeight += waterDepth;

            return body;
        }
    }
}
