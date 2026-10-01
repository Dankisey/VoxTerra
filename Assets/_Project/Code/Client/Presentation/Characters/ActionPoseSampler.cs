using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Поза удара и поза лука на этот кадр, с весом против процедурной стойки.</summary>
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

        private readonly PlayerNetworkBridge _bridge;
        private readonly CombatCatalog _combatCatalog;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly CharacterAnimationSettings _settings;
        private readonly StrikePlayback _strike = new StrikePlayback();
        private readonly StrikePlayback _bow = new StrikePlayback();

        private StrikeMotionData _lastStrikeMotion;
        private CombatActionPhase _lastStrikeFinalPhase = CombatActionPhase.Finish;
        private BowMotionData _lastBowMotion;

        public ActionPoseSampler(
            PlayerNetworkBridge bridge,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            CharacterAnimationSettings settings
        )
        {
            _bridge = bridge;
            _combatCatalog = combatCatalog;
            _presentationCatalog = presentationCatalog;
            _settings = settings;
        }

        /// <summary>Где сейчас удар: фаза, доля и идёт ли возврат в стойку.</summary>
        public StrikePlayback Strike => _strike;

        public void StopStrike()
        {
            _strike.Stop();
        }

        public void StopBow()
        {
            _bow.Stop();
        }

        public bool TryGetStrikeSample(uint tick, float alpha, out StrikeSample sample, out float weight)
        {
            bool hasAction = _bridge.TryGetVisibleAction(out VisibleCombatAction action);

            if (hasAction && TryFindStrikeMotion(action, out StrikeMotionData motion, out int phaseDurationTicks))
            {
                _strike.Update(tick, alpha, action, phaseDurationTicks);
                _lastStrikeMotion = motion;
                _lastStrikeFinalPhase = ActionMotionFinder.FinalPhaseOf(action.ActionId);
                sample = StrikeMotion.Evaluate(motion, _strike.Phase, _strike.Progress);
                weight = FULL_WEIGHT;

                return true;
            }

            return TryReleaseStrike(tick, alpha, hasAction, out sample, out weight);
        }

        /// <remarks>
        /// Проверки «дошёл ли до конца» у лука нет: оборванное натяжение — обычное действие игрока,
        /// а не прерванная анимация.
        /// </remarks>
        public bool TryGetBowSample(uint tick, float alpha, out BowSample sample, out float weight)
        {
            bool hasAction = _bridge.TryGetVisibleAction(out VisibleCombatAction action);

            if (hasAction && TryFindBowMotion(action, out BowMotionData motion, out int phaseDurationTicks))
            {
                _bow.Update(tick, alpha, action, phaseDurationTicks);
                _lastBowMotion = motion;
                sample = BowMotion.Evaluate(motion, _bow.Phase, _bow.Progress);
                weight = FULL_WEIGHT;

                return true;
            }

            sample = default;
            weight = NO_WEIGHT;

            bool isReleasing = _lastBowMotion != null
                && _bow.Release(tick, alpha, _settings.Pose.StrikeReleaseTicks, BOW_ALWAYS_FINISHES);

            if (isReleasing == false)
                return false;

            sample = BowMotion.Evaluate(_lastBowMotion, CombatActionPhase.Recovery, PHASE_END);
            weight = _bow.Weight;

            return true;
        }

        /// <remarks>
        /// Доигрывается удар, дошедший до своей последней фазы (у способности это отход, фиксации у неё
        /// нет), и прерванный: прерывание гасит удар в начале активной фазы, и без доигрывания отбитый
        /// удар выглядел не начинавшимся. Незаконченный по другим причинам не доигрывается.
        /// </remarks>
        private bool TryReleaseStrike(uint tick, float alpha, bool hasAction, out StrikeSample sample, out float weight)
        {
            sample = default;
            weight = NO_WEIGHT;

            CombatActionPhase visiblePhase = _bridge.VisibleActionPhase;
            bool wasFinished = hasAction == false
                && visiblePhase == CombatActionPhase.Neutral
                && _strike.Phase == _lastStrikeFinalPhase;
            bool wasInterrupted = visiblePhase == CombatActionPhase.Stagger;
            int releaseTicks = wasInterrupted ? _settings.Pose.StrikeInterruptTicks : _settings.Pose.StrikeReleaseTicks;

            bool isReleasing = _lastStrikeMotion != null
                && _strike.Release(tick, alpha, releaseTicks, wasFinished || wasInterrupted);

            if (isReleasing == false)
                return false;

            sample = StrikeMotion.Evaluate(_lastStrikeMotion, _strike.Phase, _strike.Progress);
            weight = _strike.Weight;

            return true;
        }

        private bool TryFindStrikeMotion(in VisibleCombatAction action, out StrikeMotionData motion, out int phaseDurationTicks)
        {
            return ActionMotionFinder.TryFindMotion(
                _combatCatalog,
                _presentationCatalog,
                _bridge.EquippedWeaponId,
                _bridge.Abilities,
                action,
                out motion,
                out phaseDurationTicks
            );
        }

        private bool TryFindBowMotion(in VisibleCombatAction action, out BowMotionData motion, out int phaseDurationTicks)
        {
            return ActionMotionFinder.TryFindBowMotion(
                _combatCatalog,
                _presentationCatalog,
                _bridge.EquippedWeaponId,
                action,
                out motion,
                out phaseDurationTicks
            );
        }
    }
}
