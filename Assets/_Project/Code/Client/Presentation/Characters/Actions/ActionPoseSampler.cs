using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;

namespace _Project.Code.Client.Presentation.Characters.Actions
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
        private bool _wasLastStrikeCreatureAttack;
        private PoseTrack _lastBowTrack;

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
            if (action.HasVisibleAction && TryFindStrikeTrack(action, out PoseTrack track, out int phaseDurationTicks))
            {
                _strike.Update(tick, alpha, action.VisibleAction, phaseDurationTicks);
                _lastStrikeTrack = track;
                _lastStrikeFinalPhase = FinalStrikePhaseOf(action);
                _wasLastStrikeCreatureAttack = action.VisibleAction.ActionId == (ushort)CombatActionId.CreatureAttack;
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
        public bool TryGetBowMoment(in HumanoidActionInput action, uint tick, float alpha, out PoseTrackMoment moment, out float weight)
        {
            if (action.HasVisibleAction && TryFindBowTrack(action, out PoseTrack track, out int phaseDurationTicks))
            {
                _bow.Update(tick, alpha, action.VisibleAction, phaseDurationTicks);
                _lastBowTrack = track;
                moment = new PoseTrackMoment(track, ActionMotionFinder.BowTrackPhaseOf(_bow.Phase), _bow.Progress);
                weight = FULL_WEIGHT;

                return true;
            }

            moment = default;
            weight = NO_WEIGHT;

            bool isReleasing = _lastBowTrack != null
                && _bow.TryContinueRelease(tick, alpha, _settings.Pose.StrikeReleaseTicks, BOW_ALWAYS_FINISHES);

            if (isReleasing == false)
                return false;

            moment = new PoseTrackMoment(_lastBowTrack, ActionMotionFinder.BowTrackPhaseOf(CombatActionPhase.Recovery), PHASE_END);
            weight = _bow.Weight;

            return true;
        }

        /// <remarks>
        /// Доигрывается удар, дошедший до своей последней фазы, прерванный — прерывание гасит удар в начале активной
        /// фазы, и без доигрывания отбитый удар выглядел не начавшимся, — и отменённый замах существа. Удар игрока,
        /// оборванный без прерывания, — отказ сервера в предсказанном ударе: его убирают сразу.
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
            return new PoseTrackMoment(track, ActionMotionFinder.StrikeTrackPhaseOf(_strike.Phase), _strike.Progress);
        }

        private CombatActionPhase FinalStrikePhaseOf(in HumanoidActionInput action)
        {
            bool isCreatureAttack = action.VisibleAction.ActionId == (ushort)CombatActionId.CreatureAttack;

            if (isCreatureAttack == false)
                return ActionMotionFinder.FinalPhaseOf(action.VisibleAction.ActionId);

            return ActionMotionFinder.CreatureFinalPhaseOf(_combatCatalog?.Definitions.ActionById(action.State.DefinitionId));
        }

        /// <remarks>У существа удар — поза его атаки, у игрока — оружия или способности.</remarks>
        private bool TryFindStrikeTrack(in HumanoidActionInput action, out PoseTrack track, out int phaseDurationTicks)
        {
            bool isCreatureAttack = action.VisibleAction.ActionId == (ushort)CombatActionId.CreatureAttack;

            if (isCreatureAttack)
            {
                return ActionMotionFinder.TryFindCreatureStrikeTrack(
                    _combatCatalog,
                    _presentationCatalog,
                    action.State.DefinitionId,
                    action.VisibleAction,
                    out track,
                    out phaseDurationTicks
                );
            }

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
        private bool TryFindBowTrack(in HumanoidActionInput action, out PoseTrack track, out int phaseDurationTicks)
        {
            bool isCreatureAttack = action.VisibleAction.ActionId == (ushort)CombatActionId.CreatureAttack;

            if (isCreatureAttack)
            {
                return ActionMotionFinder.TryFindCreatureBowTrack(
                    _combatCatalog,
                    _presentationCatalog,
                    action.State.DefinitionId,
                    action.VisibleAction,
                    out track,
                    out phaseDurationTicks
                );
            }

            return ActionMotionFinder.TryFindBowTrack(
                _combatCatalog,
                _presentationCatalog,
                action.EquippedWeaponId,
                action.VisibleAction,
                out track,
                out phaseDurationTicks
            );
        }
    }
}
