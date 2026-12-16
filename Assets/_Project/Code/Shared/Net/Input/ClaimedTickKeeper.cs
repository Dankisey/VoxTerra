namespace _Project.Code.Shared.Net.Input
{
    public sealed class ClaimedTickKeeper
    {
        // Absorbs the small tick corrections FishNet makes on every timing update, so exact-tick triggers are never skipped or repeated.
        public const long SNAP_DISTANCE_TICKS = 2L;

        private uint _lastClaimedTick;
        private bool _hasClaimedTick;

        public uint ClaimNext(uint sourceTick)
        {
            uint claimedTick = _hasClaimedTick ? FollowingClaimOf(sourceTick) : sourceTick;

            _lastClaimedTick = claimedTick;
            _hasClaimedTick = true;

            return claimedTick;
        }

        private uint FollowingClaimOf(uint sourceTick)
        {
            uint nextTick = _lastClaimedTick + 1u;
            long distance = System.Math.Abs((long)sourceTick - nextTick);
            bool isSourceFarAway = distance > SNAP_DISTANCE_TICKS;

            return isSourceFarAway ? sourceTick : nextTick;
        }
    }
}
