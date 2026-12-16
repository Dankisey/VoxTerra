using _Project.Code.Shared.Combat.Hitboxes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net.Input
{
    public sealed class RemoteInputSanitizer
    {
        private const float MAX_MOVE_AXIS = 1f;

        private readonly LookAngleLimiter _lookAngleLimiter;

        private uint _lastClaimedTick;
        private bool _hasClaimedTick;

        public RemoteInputSanitizer(LookAngleLimiter lookAngleLimiter)
        {
            _lookAngleLimiter = lookAngleLimiter;
        }

        public InputCommand Sanitize(InputCommand command, InputCommand knownLook, uint serverTick)
        {
            InputCommand sanitized = WithFiniteValues(command, knownLook);
            sanitized.ClaimedTick = AcceptClaimedTick(ClaimToFollow(command.ClaimedTick), serverTick);

            return sanitized;
        }

        public InputCommand SanitizeFill(InputCommand fill, uint serverTick)
        {
            InputCommand sanitized = WithFiniteValues(fill, fill);
            sanitized.ClaimedTick = AcceptClaimedTick(LowestClaimedTickAt(serverTick), serverTick);

            return sanitized;
        }

        public InputCommand WithFiniteValues(InputCommand command, InputCommand knownLook)
        {
            InputCommand sanitized = command;
            float finiteYaw = FiniteOr(command.Yaw, knownLook.Yaw);
            float finitePitch = FiniteOr(command.Pitch, knownLook.Pitch);

            sanitized.MoveAxis = MoveAxisOf(command.MoveAxis);
            sanitized.Yaw = _lookAngleLimiter.WrapYaw(finiteYaw);
            sanitized.Pitch = _lookAngleLimiter.ClampPitch(finitePitch);
            sanitized.CameraPosition = FiniteOr(command.CameraPosition, knownLook.CameraPosition);
            sanitized.AimPoint = FiniteOr(command.AimPoint, knownLook.AimPoint);

            return sanitized;
        }

        // Each step moves the player's axis by one; only a jump as large as an owner snap is followed.
        private uint ClaimToFollow(uint ownerClaimedTick)
        {
            if (_hasClaimedTick == false)
                return ownerClaimedTick;

            uint nextTick = _lastClaimedTick + 1u;
            bool isOwnerSnappedAhead = (long)ownerClaimedTick - nextTick > ClaimedTickKeeper.SNAP_DISTANCE_TICKS;

            return isOwnerSnappedAhead ? ownerClaimedTick : nextTick;
        }

        private uint AcceptClaimedTick(uint claimedTick, uint serverTick)
        {
            uint raisedTick = math.max(claimedTick, LowestClaimedTickAt(serverTick));
            uint acceptedTick = math.min(raisedTick, serverTick);

            _lastClaimedTick = acceptedTick;
            _hasClaimedTick = true;

            return acceptedTick;
        }

        private uint LowestClaimedTickAt(uint serverTick)
        {
            bool canRewindFullWindow = serverTick > CombatHistory.MAX_REWIND_TICKS;
            uint windowStart = canRewindFullWindow ? serverTick - CombatHistory.MAX_REWIND_TICKS : 0u;

            if (_hasClaimedTick == false)
                return windowStart;

            return math.max(windowStart, _lastClaimedTick + 1u);
        }

        private float2 MoveAxisOf(float2 moveAxis)
        {
            bool isFinite = math.all(math.isfinite(moveAxis));
            bool isWithinRange = math.all(math.abs(moveAxis) <= MAX_MOVE_AXIS);
            bool isHonestAxis = isFinite && isWithinRange;

            return isHonestAxis ? moveAxis : float2.zero;
        }

        private float FiniteOr(float value, float fallback)
        {
            return math.isfinite(value) ? value : fallback;
        }

        private float3 FiniteOr(float3 value, float3 fallback)
        {
            return math.all(math.isfinite(value)) ? value : fallback;
        }
    }
}
