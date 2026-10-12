using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <remarks>
    /// Положение внутри движения — чистая функция от тика. Вес нужен только на выходе: когда действие
    /// кончилось, поза ещё несколько тиков отдаёт кости стойке, иначе каждая связка кончалась щелчком.
    /// </remarks>
    public sealed class ActionPoseSampler
    {
        private const float FULL_WEIGHT = 1f;
        private const float NO_WEIGHT = 0f;
        private const float PHASE_END = 1f;
        private const bool BOW_ALWAYS_FINISHES = true;

        private readonly CombatCatalog _combatCatalog;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly CharacterAnimationSettings _settings;
        private readonly StrikePlayback _strike = new StrikePlayback();
        private readonly StrikePlayback _bow = new StrikePlayback();

        private PoseTrack _lastStrikeTrack;
        private CombatActionPhase _lastStrikeFinalPhase = CombatActionPhase.Finish;
        private BowMotionData _lastBowMotion;

        public ActionPoseSampler(
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            CharacterAnimationSettings settings
        )
        {
            _combatCatalog = combatCatalog;
            _presentationCatalog = presentationCatalog;
            _settings = settings;
        }

        public StrikePlayback Strike => _strike;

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
            if (action.HasVisibleAction && TryFindStrikeTrack(action, out PoseTrack track, out int phaseDurationTicks))
            {
                _strike.Update(tick, alpha, action.VisibleAction, phaseDurationTicks);
                _lastStrikeTrack = track;
                _lastStrikeFinalPhase = ActionMotionFinder.FinalPhaseOf(action.VisibleAction.ActionId);
                moment = StrikeMomentOf(track);
                weight = FULL_WEIGHT;

                return true;
            }

            return TryReleaseStrike(action, tick, alpha, out moment, out weight);
        }

        /// <remarks>
        /// Проверки «дошёл ли до конца» у лука нет: оборванное натяжение — обычное действие игрока,
        /// а не прерванная анимация.
        /// </remarks>
        public bool TryGetBowSample(in HumanoidActionInput action, uint tick, float alpha, out BowSample sample, out float weight)
        {
            if (action.HasVisibleAction && TryFindBowMotion(action, out BowMotionData motion, out int phaseDurationTicks))
            {
                _bow.Update(tick, alpha, action.VisibleAction, phaseDurationTicks);
                _lastBowMotion = motion;
                sample = BowMotion.Evaluate(motion, _bow.Phase, _bow.Progress);
                weight = FULL_WEIGHT;

                return true;
            }

            sample = default;
            weight = NO_WEIGHT;

            bool isReleasing = _lastBowMotion != null
                && _bow.TryContinueRelease(tick, alpha, _settings.Pose.StrikeReleaseTicks, BOW_ALWAYS_FINISHES);

            if (isReleasing == false)
                return false;

            sample = BowMotion.Evaluate(_lastBowMotion, CombatActionPhase.Recovery, PHASE_END);
            weight = _bow.Weight;

            return true;
        }

        /// <remarks>
        /// Доигрывается удар, дошедший до своей последней фазы, и прерванный: прерывание гасит удар в начале активной
        /// фазы, и без доигрывания отбитый удар выглядел не начавшимся.
        /// </remarks>
        private bool TryReleaseStrike(in HumanoidActionInput action, uint tick, float alpha, out PoseTrackMoment moment, out float weight)
        {
            moment = default;
            weight = NO_WEIGHT;

            CombatActionPhase visiblePhase = action.VisiblePhase;
            bool wasFinished = action.HasVisibleAction == false
                && visiblePhase == CombatActionPhase.Neutral
                && _strike.Phase == _lastStrikeFinalPhase;
            bool wasInterrupted = visiblePhase == CombatActionPhase.Stagger;
            int releaseTicks = wasInterrupted ? _settings.Pose.StrikeInterruptTicks : _settings.Pose.StrikeReleaseTicks;

            bool isReleasing = _lastStrikeTrack != null
                && _strike.TryContinueRelease(tick, alpha, releaseTicks, wasFinished || wasInterrupted);

            if (isReleasing == false)
                return false;

            moment = StrikeMomentOf(_lastStrikeTrack);
            weight = _strike.Weight;

            return true;
        }

        private PoseTrackMoment StrikeMomentOf(PoseTrack track)
        {
            return new PoseTrackMoment(track, ActionMotionFinder.StrikeTrackPhaseOf(_strike.Phase), _strike.Progress);
        }

        private bool TryFindStrikeTrack(in HumanoidActionInput action, out PoseTrack track, out int phaseDurationTicks)
        {
            return ActionMotionFinder.TryFindStrikeTrack(
                _combatCatalog,
                _presentationCatalog,
                action.EquippedWeaponId,
                action.Abilities,
                action.VisibleAction,
                out track,
                out phaseDurationTicks
            );
        }

        /// <remarks>У существа лук — поза его атаки, у игрока — оружия.</remarks>
        private bool TryFindBowMotion(in HumanoidActionInput action, out BowMotionData motion, out int phaseDurationTicks)
        {
            bool isCreatureAttack = action.VisibleAction.ActionId == (ushort)CombatActionId.CreatureAttack;

            if (isCreatureAttack)
            {
                return ActionMotionFinder.TryFindCreatureBowMotion(
                    _combatCatalog,
                    _presentationCatalog,
                    action.State.DefinitionId,
                    action.VisibleAction,
                    out motion,
                    out phaseDurationTicks
                );
            }

            return ActionMotionFinder.TryFindBowMotion(
                _combatCatalog,
                _presentationCatalog,
                action.EquippedWeaponId,
                action.VisibleAction,
                out motion,
                out phaseDurationTicks
            );
        }
    }
}
