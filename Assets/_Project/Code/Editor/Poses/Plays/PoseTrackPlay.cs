using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.World;

namespace _Project.Code.Editor.Poses.Plays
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
        public virtual int ShownTicks => ActionTicks + RELEASE_TICKS;

        public bool HasWeaponPose { get; protected set; }

        public virtual bool IsBow => false;

        public abstract float PreviewFocusHeight { get; }

        public virtual PosePreviewMotionKind MotionKind => PosePreviewMotionKind.None;

        public virtual PoseMotionPreview PreviewMotion => null;

        public virtual float FullSwimSpeed => 0f;

        public virtual IWorld PreviewWorld => null;

        public virtual PoseClimbRecording ClimbRecording => null;

        public abstract IPosePreviewStand CreatePreviewStand(IWorld world);

        public virtual void Prepare()
        {
        }

        public virtual bool TryGetTrackPhase(int index, out PosePhaseMark selected)
        {
            foreach (PosePhaseMark phase in _phases)
            {
                bool playsPart = phase.HasTrackPhase ? phase.TrackPhaseIndex == index : IsPlayingTrackPhase(index, phase.Phase);

                if (playsPart)
                {
                    selected = phase;

                    return true;
                }
            }

            selected = default;

            return false;
        }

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

        protected void SetPhases(IReadOnlyList<PosePhaseMark> phases)
        {
            _phases.Clear();
            ActionTicks = 0;

            foreach (PosePhaseMark phase in phases)
            {
                _phases.Add(phase);
                ActionTicks = System.Math.Max(ActionTicks, phase.EndTick);
            }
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
