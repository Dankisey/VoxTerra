using System.Collections.Generic;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Hitboxes
{
    public struct CombatHistoryPose
    {
        public uint NetworkId;
        public float3 Position;
        public quaternion Rotation;

        public BodyHitbox Hitbox;
        public bool IsAlive;
        public bool IsInvulnerable;
    }

    public enum CombatLagCompensationRejectReason : byte
    {
        None,
        FutureTick,
        TooOld,
        ReplayedRequest
    }

    public interface ICombatHistory
    {
        void BeginTick(uint tick);
        void Record(CombatHistoryPose pose);
        bool TryGetPose(uint tick, uint networkId, out CombatHistoryPose pose);
        bool CanRewindTo(uint serverTick, uint tick);
        bool TryAcceptAction(uint serverTick, uint sourceNetworkId, uint actionInstanceId, uint claimedTick, ushort requestId);
        CombatLagCompensationRejectReason LastRejectReason(uint sourceNetworkId);
        void Forget(uint sourceNetworkId);
    }

    public sealed class CombatHistory : ICombatHistory
    {
        public const uint MAX_REWIND_TICKS = 15u;

        private const int FRAME_CAPACITY = 32;
        private const int HALF_REQUEST_ID_RANGE = ushort.MaxValue / 2;

        private readonly Frame[] _frames;
        private readonly Dictionary<uint, AcceptedAction> _acceptedActions = new Dictionary<uint, AcceptedAction>();

        private int _currentFrameIndex;

        public CombatHistory()
        {
            _frames = CreateFrames();
        }

        public void BeginTick(uint tick)
        {
            _currentFrameIndex = FrameIndexOf(tick);
            Frame frame = _frames[_currentFrameIndex];
            frame.Tick = tick;
            frame.Poses.Clear();
        }

        public void Record(CombatHistoryPose pose)
        {
            _frames[_currentFrameIndex].Poses[pose.NetworkId] = pose;
        }

        public bool TryGetPose(uint tick, uint networkId, out CombatHistoryPose pose)
        {
            Frame frame = _frames[FrameIndexOf(tick)];
            bool isFrameOverwritten = frame.Tick != tick;

            if (isFrameOverwritten)
            {
                pose = default(CombatHistoryPose);

                return false;
            }

            return frame.Poses.TryGetValue(networkId, out pose);
        }

        public bool CanRewindTo(uint serverTick, uint tick)
        {
            return TickRejectReasonOf(serverTick, tick) == CombatLagCompensationRejectReason.None;
        }

        public bool TryAcceptAction(uint serverTick, uint sourceNetworkId, uint actionInstanceId, uint claimedTick, ushort requestId)
        {
            bool hasPrevious = _acceptedActions.TryGetValue(sourceNetworkId, out AcceptedAction previous);
            bool isSameAction = hasPrevious && previous.ActionInstanceId == actionInstanceId;

            if (isSameAction)
                return previous.IsAccepted;

            CombatLagCompensationRejectReason reason = TickRejectReasonOf(serverTick, claimedTick);
            bool isReplayed = reason == CombatLagCompensationRejectReason.None
                && hasPrevious
                && IsNewerAcrossWrap(requestId, previous.RequestId) == false;

            if (isReplayed)
                reason = CombatLagCompensationRejectReason.ReplayedRequest;

            bool isAccepted = reason == CombatLagCompensationRejectReason.None;
            _acceptedActions[sourceNetworkId] = new AcceptedAction(actionInstanceId, requestId, isAccepted, reason);

            return isAccepted;
        }

        public CombatLagCompensationRejectReason LastRejectReason(uint sourceNetworkId)
        {
            return _acceptedActions.TryGetValue(sourceNetworkId, out AcceptedAction accepted)
                ? accepted.RejectReason
                : CombatLagCompensationRejectReason.None;
        }

        public void Forget(uint sourceNetworkId)
        {
            _acceptedActions.Remove(sourceNetworkId);
        }

        private Frame[] CreateFrames()
        {
            Frame[] frames = new Frame[FRAME_CAPACITY];

            for (int index = 0; index < frames.Length; index++)
                frames[index] = new Frame();

            return frames;
        }

        private int FrameIndexOf(uint tick)
        {
            return (int)(tick % FRAME_CAPACITY);
        }

        private CombatLagCompensationRejectReason TickRejectReasonOf(uint serverTick, uint claimedTick)
        {
            if (claimedTick > serverTick)
                return CombatLagCompensationRejectReason.FutureTick;

            uint ticksAgo = serverTick - claimedTick;

            return ticksAgo > MAX_REWIND_TICKS
                ? CombatLagCompensationRejectReason.TooOld
                : CombatLagCompensationRejectReason.None;
        }

        private bool IsNewerAcrossWrap(ushort candidate, ushort previous)
        {
            ushort difference = (ushort)(candidate - previous);

            return difference != 0 && difference < HALF_REQUEST_ID_RANGE;
        }

        private sealed class Frame
        {
            public readonly Dictionary<uint, CombatHistoryPose> Poses = new Dictionary<uint, CombatHistoryPose>();

            public uint Tick;
        }

        private readonly struct AcceptedAction
        {
            public readonly uint ActionInstanceId;
            public readonly ushort RequestId;
            public readonly bool IsAccepted;
            public readonly CombatLagCompensationRejectReason RejectReason;

            public AcceptedAction(uint actionInstanceId, ushort requestId, bool isAccepted, CombatLagCompensationRejectReason rejectReason)
            {
                ActionInstanceId = actionInstanceId;
                RequestId = requestId;
                IsAccepted = isAccepted;
                RejectReason = rejectReason;
            }
        }
    }
}
