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

        /// <summary>Форма, по которой в бойца попадают на этом тике: поза меняет её — в воде и на планере он лежит.</summary>
        public BodyHitbox Hitbox;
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
        bool CanRewindTo(uint serverTick, uint tick);
        bool TryAcceptAction(uint serverTick, uint sourceNetworkId, uint actionInstanceId, uint claimedTick, ushort requestId);
        CombatLagCompensationRejectReason LastRejectReason(uint sourceNetworkId);
        void Forget(uint sourceNetworkId);
    }

    /// <summary>
    /// Ограниченная история lag-compensation. Это кэш состояния ECS, а не второй хозяин
    /// игрового состояния: каждый тик перезаписывает свой кадр целиком.
    /// </summary>
    public sealed class CombatHistory : ICombatHistory
    {
        public const uint MAX_REWIND_TICKS = 15u;

        private const int FRAME_CAPACITY = 32;
        private const int HALF_REQUEST_ID_RANGE = ushort.MaxValue / 2;

        private readonly Frame[] _frames = CreateFrames();
        private readonly Dictionary<uint, AcceptedAction> _acceptedActions = new Dictionary<uint, AcceptedAction>();

        private int _currentFrameIndex;

        public void BeginTick(uint tick)
        {
            _currentFrameIndex = FrameIndexOf(tick);
            Frame frame = _frames[_currentFrameIndex];
            frame.Tick = tick;
            frame.Poses.Clear();
        }

        /// <remarks>Повторная запись той же сущности в тике заменяет прежнюю: кадр — снимок, а не журнал.</remarks>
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

        /// <remarks>
        /// Спрашивается на каждом шаге, который судят в прошлом, а не один раз на действие:
        /// каждый шаг заявляет свой тик, и принятый старт не делает законным любой следующий.
        /// </remarks>
        public bool CanRewindTo(uint serverTick, uint tick)
        {
            return TickRejectReasonOf(serverTick, tick) == CombatLagCompensationRejectReason.None;
        }

        /// <summary>Можно ли выбирать цели по их позам на этом тике: история есть, и тик внутри окна отката.</summary>
        /// <remarks>Одно окно на весь бой: способности без него откатывались на всю глубину истории, до секунды.</remarks>
        public static bool CanUsePastPoses(ICombatHistory history, uint serverTick, uint tick)
        {
            return history != null && history.CanRewindTo(serverTick, tick);
        }

        /// <remarks>
        /// Решение принимается один раз на экземпляр действия: повторный вопрос про то же действие
        /// получает прежний ответ и не проверяет request ID заново.
        /// </remarks>
        public bool TryAcceptAction(uint serverTick, uint sourceNetworkId, uint actionInstanceId, uint claimedTick, ushort requestId)
        {
            bool hasPrevious = _acceptedActions.TryGetValue(sourceNetworkId, out AcceptedAction previous);
            bool isSameAction = hasPrevious && previous.ActionInstanceId == actionInstanceId;

            if (isSameAction)
                return previous.IsAccepted;

            CombatLagCompensationRejectReason reason = TickRejectReasonOf(serverTick, claimedTick);
            bool isReplayed = reason == CombatLagCompensationRejectReason.None
                && hasPrevious
                && IsNewer(requestId, previous.RequestId) == false;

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

        /// <remarks>
        /// <c>NetworkId</c> не переиспользуются, поэтому без этого вызова запись ушедшей сущности жила бы
        /// до конца сервера. Позы не трогаются: их кадры перезаписываются сами.
        /// </remarks>
        public void Forget(uint sourceNetworkId)
        {
            _acceptedActions.Remove(sourceNetworkId);
        }

        private static Frame[] CreateFrames()
        {
            Frame[] frames = new Frame[FRAME_CAPACITY];

            for (int index = 0; index < frames.Length; index++)
                frames[index] = new Frame();

            return frames;
        }

        private static int FrameIndexOf(uint tick)
        {
            return (int)(tick % FRAME_CAPACITY);
        }

        private static CombatLagCompensationRejectReason TickRejectReasonOf(uint serverTick, uint claimedTick)
        {
            if (claimedTick > serverTick)
                return CombatLagCompensationRejectReason.FutureTick;

            uint ticksAgo = serverTick - claimedTick;

            return ticksAgo > MAX_REWIND_TICKS
                ? CombatLagCompensationRejectReason.TooOld
                : CombatLagCompensationRejectReason.None;
        }

        /// <summary>Сравнение с переполнением: ID идёт по кругу, «новее» — не дальше половины круга вперёд.</summary>
        private static bool IsNewer(ushort candidate, ushort previous)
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
