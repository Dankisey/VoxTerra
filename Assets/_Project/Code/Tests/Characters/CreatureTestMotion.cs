using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    public sealed class CreatureTestMotion
    {
        private const float LINE_END_DISTANCE = 0.5f;

        private const float FLIGHT_PROBE_UP = 32f;

        private const float FLIGHT_PROBE_DOWN = 64f;

        private const float LOOK_AHEAD_STEP = 0.5f;

        private const float ARRIVAL_MIN_SHARE = 0.15f;

        private readonly bool _isFlying;

        private float3 _position;
        private float _yaw;
        private float _renderedHeight;
        private float3 _anchor;
        private float3 _circleCenter;
        private float3 _lineDirection;
        private bool _isReturning;
        private bool _isBlocked;
        private float _speed;
        private bool _hasArrived;
        private readonly FootGroundQuery _footGroundQuery;
        private readonly FootMotionMath _footMotionMath;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CreatureTestMotion(float3 feet, float yaw, bool isFlying = false)
        {
            _footGroundQuery = _testComposition.Get<FootGroundQuery>();
            _footMotionMath = _testComposition.Get<FootMotionMath>();
            _position = feet;
            _yaw = yaw;
            _renderedHeight = feet.y;
            _isFlying = isFlying;
        }

        public bool IsFlying => _isFlying;

        public float3 FeetPosition => _position;

        public float3 RenderedFeetPosition => new float3(_position.x, _renderedHeight, _position.z);

        public float Yaw => _yaw;

        public quaternion Rotation => quaternion.RotateY(_yaw);

        public bool IsBlocked => _isBlocked;

        public void Restart(CreatureTestMotionSettings settings)
        {
            _lineDirection = ForwardOf(_yaw);
            _isReturning = false;
            _anchor = _position;
            _circleCenter = _position + RightOf(_yaw) * settings.CircleRadius;
        }

        public void Step(
            CreatureTestRoute route,
            float3 target,
            float speed,
            float deltaTime,
            IWorld world,
            CreatureTestMotionSettings settings
        )
        {
            _isBlocked = false;

            bool hasDirection = TryDesiredDirection(route, target, settings, out float3 direction);
            float wantedSpeed = hasDirection ? speed * ArrivalShareOf(route, target, settings) : 0f;

            _speed = MovedTowards(_speed, wantedSpeed, settings.Acceleration * deltaTime);

            if (hasDirection)
                Turn(direction, settings.TurnDegreesPerSecond, deltaTime);

            if (_speed > 0f)
            {
                float3 heading = hasDirection ? direction : ForwardOf(_yaw);
                float alignedSpeed = _speed * AlignedShareOf(heading, settings.TurningSpeedShare);
                Advance(route, alignedSpeed, deltaTime, world, settings);
            }

            if (_isFlying)
            {
                HoldFlightHeight(world, settings, deltaTime);

                return;
            }

            _renderedHeight = _footMotionMath.SmoothedScalar(_renderedHeight, _position.y, deltaTime, settings.HeightTimeConstant);
        }

        public float HeightAboveGround(IWorld world, CreatureTestMotionSettings settings)
        {
            float3 rendered = RenderedFeetPosition;

            return rendered.y - GroundUnder(world, rendered, settings);
        }

        public float HighestGroundAhead(IWorld world, CreatureTestMotionSettings settings)
        {
            float3 rendered = RenderedFeetPosition;
            float3 forward = ForwardOf(_yaw);
            float highest = GroundUnder(world, rendered, settings);

            for (float distance = LOOK_AHEAD_STEP; distance <= settings.FlightLookAhead; distance += LOOK_AHEAD_STEP)
                highest = math.max(highest, GroundUnder(world, rendered + forward * distance, settings));

            return highest;
        }

        private void HoldFlightHeight(IWorld world, CreatureTestMotionSettings settings, float deltaTime)
        {
            float wantedHeight = HighestGroundAhead(world, settings) + settings.HoverHeight;
            float smoothedHeight = _footMotionMath.SmoothedScalar(_renderedHeight, wantedHeight, deltaTime, settings.ClimbTimeConstant);
            float lowestHeight = GroundUnder(world, RenderedFeetPosition, settings) + settings.MinClearance;

            _position.y = wantedHeight;
            _renderedHeight = math.max(smoothedHeight, lowestHeight);
        }

        private float GroundUnder(IWorld world, float3 point, CreatureTestMotionSettings settings)
        {
            int column = (int)math.floor(point.x);
            int depth = (int)math.floor(point.z);
            int top = (int)math.floor(point.y + FLIGHT_PROBE_UP);
            int bottom = (int)math.floor(point.y - FLIGHT_PROBE_DOWN);

            for (int y = top; y >= bottom; y--)
            {
                if (world.GetBlock(new int3(column, y, depth)) != BlockType.Air)
                    return y + 1;
            }

            return point.y - settings.HoverHeight;
        }

        private bool TryDesiredDirection(CreatureTestRoute route, float3 target, CreatureTestMotionSettings settings, out float3 direction)
        {
            switch (route)
            {
                case CreatureTestRoute.Circle:
                    direction = CircleDirection(settings.CircleRadius);

                    return true;

                case CreatureTestRoute.Line:
                    direction = LineDirection(settings.LineLength);

                    return true;

                case CreatureTestRoute.FollowPlayer:
                case CreatureTestRoute.ToCrosshair:
                    return TryDirectionTo(target, settings, out direction);

                default:
                    direction = float3.zero;

                    return false;
            }
        }

        private float3 CircleDirection(float radius)
        {
            float3 radial = Flat(_position - _circleCenter);
            float distance = math.length(radial);
            float3 outward = distance > math.EPSILON ? radial / distance : -RightOf(_yaw);
            float3 tangent = math.cross(math.up(), outward);
            float radiusCorrection = (radius - distance) / radius;

            return math.normalizesafe(tangent + outward * radiusCorrection);
        }

        private float3 LineDirection(float length)
        {
            float3 end = _isReturning ? _anchor : _anchor + _lineDirection * length;
            float3 toEnd = Flat(end - _position);
            float distance = math.length(toEnd);

            if (distance < LINE_END_DISTANCE)
            {
                _isReturning = _isReturning == false;

                return LineDirection(length);
            }

            return toEnd / distance;
        }

        private bool TryDirectionTo(float3 target, CreatureTestMotionSettings settings, out float3 direction)
        {
            float3 toTarget = Flat(target - _position);
            float distance = math.length(toTarget);
            float resumeDistance = _hasArrived ? settings.StopDistance + settings.RestartMargin : settings.StopDistance;
            bool isFar = distance > resumeDistance;

            direction = distance > math.EPSILON ? toTarget / distance : float3.zero;
            _hasArrived = isFar == false;

            return isFar;
        }

        private float ArrivalShareOf(CreatureTestRoute route, float3 target, CreatureTestMotionSettings settings)
        {
            bool hasTarget = route == CreatureTestRoute.FollowPlayer || route == CreatureTestRoute.ToCrosshair;

            if (hasTarget == false)
                return 1f;

            float distanceLeft = math.length(Flat(target - _position)) - settings.StopDistance;
            float share = math.saturate(distanceLeft / settings.ArrivalDistance);

            return math.max(share, ARRIVAL_MIN_SHARE);
        }

        private float MovedTowards(float current, float wanted, float maxChange)
        {
            return current + math.clamp(wanted - current, -maxChange, maxChange);
        }

        private float AlignedShareOf(float3 direction, float turningShare)
        {
            float alignment = math.dot(ForwardOf(_yaw), direction);

            return math.max(alignment, turningShare);
        }

        private void Turn(float3 direction, float degreesPerSecond, float deltaTime)
        {
            float desired = math.atan2(direction.x, direction.z);
            float difference = _footMotionMath.WrappedAngle(desired - _yaw);
            float limit = math.radians(degreesPerSecond) * deltaTime;

            _yaw = _footMotionMath.WrappedAngle(_yaw + math.clamp(difference, -limit, limit));
        }

        private void Advance(CreatureTestRoute route, float speed, float deltaTime, IWorld world, CreatureTestMotionSettings settings)
        {
            float3 next = _position + ForwardOf(_yaw) * (speed * deltaTime);

            if (_isFlying)
            {
                _position = next;

                return;
            }

            if (TryGroundAt(world, next, settings, out float ground))
            {
                _position = new float3(next.x, ground, next.z);

                return;
            }

            _isBlocked = true;

            if (route == CreatureTestRoute.Line)
                _isReturning = _isReturning == false;
        }

        private bool TryGroundAt(IWorld world, float3 point, CreatureTestMotionSettings settings, out float ground)
        {
            if (_footGroundQuery.TryFindGround(world, point, settings.MaxStepUp, settings.MaxStepDown, out ground) == false)
                return false;

            float rise = ground - _position.y;

            return rise <= settings.MaxStepUp;
        }

        private float3 Flat(float3 vector)
        {
            return new float3(vector.x, 0f, vector.z);
        }

        private float3 ForwardOf(float yaw)
        {
            return new float3(math.sin(yaw), 0f, math.cos(yaw));
        }

        private float3 RightOf(float yaw)
        {
            return new float3(math.cos(yaw), 0f, -math.sin(yaw));
        }
    }
}
