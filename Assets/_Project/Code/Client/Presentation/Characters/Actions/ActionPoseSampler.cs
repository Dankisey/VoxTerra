using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    public sealed class ActionPoseSampler
    {
        private const float FULL_WEIGHT = 1f;
        private const float NO_WEIGHT = 0f;
        private const float PHASE_END = 1f;
        private const bool BOW_ALWAYS_FINISHES = true;

        private readonly ActionPoseTrackFinder _tracks;
        private readonly CharacterAnimationSettings _settings;
        private readonly ActionPosePlayback _strike = new ActionPosePlayback();
        private readonly ActionPosePlayback _bow = new ActionPosePlayback();

        private PoseTrack _lastStrikeTrack;
        private CombatActionPhase _lastStrikeFinalPhase = CombatActionPhase.Finish;
        private bool _wasLastStrikeCreatureAttack;
        private PoseTrack _lastBowTrack;
        private readonly ActionMotionFinder _actionMotionFinder;
        private readonly ActionPoseTiming _actionPoseTiming;

        public ActionPoseSampler(
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            CharacterAnimationSettings settings,
            ActionMotionFinder actionMotionFinderDependency,
            ActionPoseTiming actionPoseTimingDependency
        )
        {
            _actionMotionFinder = actionMotionFinderDependency;
            _actionPoseTiming = actionPoseTimingDependency;
            _tracks = new ActionPoseTrackFinder(combatCatalog, presentationCatalog,
                actionMotionFinderDependency: _actionMotionFinder,
                actionPoseTimingDependency: _actionPoseTiming
            );
            _settings = settings;
        }

        public ActionPosePlayback Strike => _strike;

        public float BowPhaseElapsedTicks => _bow.PhaseElapsedTicks;

        public void StopStrike()
        {
            _strike.Stop();
        }

        public void StopBow()
        {
            _bow.Stop();
        }

        public bool TryGetStrikeMoment(in HumanoidActionInput action, uint tick, float alpha, out PoseTrackMoment moment, out float weight)
        {
            if (action.HasVisibleAction && _tracks.TryFindStrikeTrack(action, out PoseTrack track, out int phaseDurationTicks))
            {
                _strike.Update(tick, alpha, action.VisibleAction, phaseDurationTicks);
                _lastStrikeTrack = track;
                _lastStrikeFinalPhase = _tracks.FinalStrikePhaseOf(action);
                _wasLastStrikeCreatureAttack = action.VisibleAction.ActionId == (ushort)CombatActionId.CreatureAttack;
                moment = StrikeMomentOf(track);
                weight = FULL_WEIGHT;

                return true;
            }

            return TryReleaseStrike(action, tick, alpha, out moment, out weight);
        }

        public bool TryGetBowMoment(in HumanoidActionInput action, uint tick, float alpha, out PoseTrackMoment moment, out float weight)
        {
            if (action.HasVisibleAction && _tracks.TryFindBowTrack(action, out PoseTrack track, out int phaseDurationTicks))
            {
                _bow.Update(tick, alpha, action.VisibleAction, phaseDurationTicks);
                _lastBowTrack = track;
                moment = new PoseTrackMoment(track, _actionPoseTiming.BowTrackPhaseOf(_bow.Phase), _bow.Progress);
                weight = FULL_WEIGHT;

                return true;
            }

            moment = default;
            weight = NO_WEIGHT;

            bool isReleasing = _lastBowTrack != null
                && _bow.TryContinueRelease(tick, alpha, _settings.Pose.StrikeReleaseTicks, BOW_ALWAYS_FINISHES);

            if (isReleasing == false)
                return false;

            moment = new PoseTrackMoment(_lastBowTrack, _actionPoseTiming.BowTrackPhaseOf(CombatActionPhase.Recovery), PHASE_END);
            weight = _bow.Weight;

            return true;
        }

        private bool TryReleaseStrike(in HumanoidActionInput action, uint tick, float alpha, out PoseTrackMoment moment, out float weight)
        {
            moment = default;
            weight = NO_WEIGHT;

            CombatActionPhase visiblePhase = action.VisiblePhase;
            bool wasFinished = action.HasVisibleAction == false
                && visiblePhase == CombatActionPhase.Neutral
                && _strike.Phase == _lastStrikeFinalPhase;
            bool wasInterrupted = visiblePhase == CombatActionPhase.Stagger;
            bool wasCalledOff = _wasLastStrikeCreatureAttack
                && action.HasVisibleAction == false
                && visiblePhase == CombatActionPhase.Neutral
                && wasFinished == false;
            int releaseTicks = ReleaseTicksOf(wasInterrupted, wasCalledOff);

            bool isReleasing = _lastStrikeTrack != null
                && _strike.TryContinueRelease(tick, alpha, releaseTicks, wasFinished || wasInterrupted || wasCalledOff);

            if (isReleasing == false)
                return false;

            moment = StrikeMomentOf(_lastStrikeTrack);
            weight = _strike.Weight;

            return true;
        }

        private int ReleaseTicksOf(bool wasInterrupted, bool wasCalledOff)
        {
            if (wasInterrupted)
                return _settings.Pose.StrikeInterruptTicks;

            return wasCalledOff ? _settings.Pose.StrikeCancelTicks : _settings.Pose.StrikeReleaseTicks;
        }

        private PoseTrackMoment StrikeMomentOf(PoseTrack track)
        {
            return new PoseTrackMoment(track, _actionPoseTiming.StrikeTrackPhaseOf(_strike.Phase), _strike.Progress);
        }
    }
}
