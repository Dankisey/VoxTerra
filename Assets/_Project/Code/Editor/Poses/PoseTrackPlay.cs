using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Client.Presentation.Combat;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Как игра проигрывает дорожку: кто её играет, какие фазы и сколько тиков в каждой.</summary>
    /// <remarks>Время дорожке даёт тот, кто её играет, поэтому окно проигрывает не дорожку, а её хозяина.</remarks>
    public abstract class PoseTrackPlay
    {
        /// <summary>Тики стойки до действия: шагатель и тело успевают встать.</summary>
        public const int SETTLE_TICKS = 10;

        /// <summary>Тики после действия, видные на шкале: поза уходит в стойку.</summary>
        public const int RELEASE_TICKS = 15;

        private readonly List<PosePhaseMark> _phases = new List<PosePhaseMark>();

        protected PoseTrackPlay(string label)
        {
            Label = label;
        }

        public string Label { get; }

        public IReadOnlyList<PosePhaseMark> Phases => _phases;

        public int ActionTicks { get; private set; }

        /// <summary>Сколько тиков видно на шкале: всё действие и возврат в стойку.</summary>
        public int ShownTicks => ActionTicks + RELEASE_TICKS;

        public bool HasWeaponPose { get; protected set; }

        public virtual PosePreviewMotionKind MotionKind => PosePreviewMotionKind.None;

        public virtual PoseMotionPreview PreviewMotion => null;

        public virtual float FullSwimSpeed => 0f;

        public PoseTrackPlay WithWeaponPose()
        {
            HasWeaponPose = true;

            return this;
        }

        public virtual int TrackPhaseOf(CombatActionPhase phase)
        {
            return ActionMotionFinder.StrikeTrackPhaseOf(phase);
        }

        public virtual bool IsPlayingTrackPhase(int index, CombatActionPhase phase)
        {
            return TrackPhaseOf(phase) == index;
        }

        public virtual string PhaseNameOf(CombatActionPhase phase)
        {
            return phase.ToString();
        }

        protected void AddPhase(CombatActionPhase phase, int ticks)
        {
            if (ticks <= 0)
                return;

            _phases.Add(new PosePhaseMark(phase, ActionTicks, ticks));
            ActionTicks += ticks;
        }

        /// <param name="actionTick">Тик от начала действия.</param>
        protected bool TryGetPhaseAt(int actionTick, out PosePhaseMark phase)
        {
            foreach (PosePhaseMark mark in _phases)
            {
                bool isInPhase = actionTick >= mark.StartTick && actionTick < mark.EndTick;

                if (isInPhase)
                {
                    phase = mark;

                    return true;
                }
            }

            phase = default(PosePhaseMark);

            return false;
        }
    }
}
