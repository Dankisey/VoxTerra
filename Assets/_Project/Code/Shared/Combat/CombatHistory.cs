using System.Collections.Generic;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Снимок одной цели для проверки попадания в прошлом тике.</summary>
    public struct CombatHistoryPose
    {
        public uint NetworkId;
        public float3 Position;
        public quaternion Rotation;
        public float Radius;
        public float Height;
        public bool IsAlive;
        public bool IsInvulnerable;
    }

    /// <summary>Причина, по которой сервер не принял боевое намерение.</summary>
    public enum CombatLagCompensationRejectReason : byte
    {
        None,
        FutureTick,
        TooOld,
        ReplayedRequest
    }

    /// <summary>Производный серверный кэш поз и принятых боевых намерений.</summary>
    public interface ICombatHistory
    {
        void BeginTick(uint tick);
        void Record(CombatHistoryPose pose);
        bool TryGetPose(uint tick, uint networkId, out CombatHistoryPose pose);
        bool TryAcceptAction(uint serverTick, uint sourceNetworkId, uint actionInstanceId, uint claimedTick, ushort requestId);
        CombatLagCompensationRejectReason LastRejectReason(uint sourceNetworkId);
    }

    /// <summary>
    /// Ограниченная история lag-compensation. Это кэш состояния ECS, не второй хозяин
    /// игрового состояния: каждый тик перезаписывает нужный кадр полностью.
    /// </summary>
    public sealed class CombatHistory : ICombatHistory
    {
        public const uint MAX_REWIND_TICKS = 15u;

        private const int FRAME_CAPACITY = 32;

        private readonly Frame[] _frames = CreateFrames();
        private readonly Dictionary<uint, AcceptedAction> _acceptedActions = new Dictionary<uint, AcceptedAction>();
        private int _currentFrameIndex;

        public void BeginTick(uint tick)
        {
            _currentFrameIndex = (int)(tick % FRAME_CAPACITY);
            Frame frame = _frames[_currentFrameIndex];
            frame.Tick = tick;
            frame.Poses.Clear();
        }

        public void Record(CombatHistoryPose pose)
        {
            _frames[_currentFrameIndex].Poses.Add(pose.NetworkId, pose);
        }

        public bool TryGetPose(uint tick, uint networkId, out CombatHistoryPose pose)
        {
            Frame frame = _frames[tick % FRAME_CAPACITY];

            if (frame.Tick != tick)
            {
                pose = default(CombatHistoryPose);

                return false;
            }

            return frame.Poses.TryGetValue(networkId, out pose);
        }

        public bool TryAcceptAction(uint serverTick, uint sourceNetworkId, uint actionInstanceId, uint claimedTick, ushort requestId)
        {
            if (_acceptedActions.TryGetValue(sourceNetworkId, out AcceptedAction accepted)
                && accepted.ActionInstanceId == actionInstanceId)
            {
                return accepted.IsAccepted;
            }

            CombatLagCompensationRejectReason reason = ValidateTick(serverTick, claimedTick);

            if (reason == CombatLagCompensationRejectReason.None
                && _acceptedActions.TryGetValue(sourceNetworkId, out accepted)
                && accepted.HasRequestId
                && IsNewer(requestId, accepted.RequestId) == false)
            {
                reason = CombatLagCompensationRejectReason.ReplayedRequest;
            }

            bool isAccepted = reason == CombatLagCompensationRejectReason.None;
            _acceptedActions[sourceNetworkId] = new AcceptedAction(actionInstanceId, requestId, true, isAccepted, reason);

            return isAccepted;
        }

        public CombatLagCompensationRejectReason LastRejectReason(uint sourceNetworkId)
        {
            return _acceptedActions.TryGetValue(sourceNetworkId, out AcceptedAction accepted)
                ? accepted.RejectReason
                : CombatLagCompensationRejectReason.None;
        }

        private static Frame[] CreateFrames()
        {
            Frame[] frames = new Frame[FRAME_CAPACITY];

            for (int index = 0; index < frames.Length; index++)
                frames[index] = new Frame();

            return frames;
        }

        private static CombatLagCompensationRejectReason ValidateTick(uint serverTick, uint claimedTick)
        {
            if (claimedTick > serverTick)
                return CombatLagCompensationRejectReason.FutureTick;

            return serverTick - claimedTick > MAX_REWIND_TICKS
                ? CombatLagCompensationRejectReason.TooOld
                : CombatLagCompensationRejectReason.None;
        }

        private static bool IsNewer(ushort candidate, ushort previous)
        {
            ushort difference = (ushort)(candidate - previous);

            return difference != 0 && difference < ushort.MaxValue / 2;
        }

        private sealed class Frame
        {
            public uint Tick;
            public readonly Dictionary<uint, CombatHistoryPose> Poses = new Dictionary<uint, CombatHistoryPose>();
        }

        private readonly struct AcceptedAction
        {
            public readonly uint ActionInstanceId;
            public readonly ushort RequestId;
            public readonly bool HasRequestId;
            public readonly bool IsAccepted;
            public readonly CombatLagCompensationRejectReason RejectReason;

            public AcceptedAction(uint actionInstanceId, ushort requestId, bool hasRequestId, bool isAccepted, CombatLagCompensationRejectReason rejectReason)
            {
                ActionInstanceId = actionInstanceId;
                RequestId = requestId;
                HasRequestId = hasRequestId;
                IsAccepted = isAccepted;
                RejectReason = rejectReason;
            }
        }
    }
}
