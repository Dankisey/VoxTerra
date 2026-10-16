using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    /// <summary>Общая фаза, очередь отрывов, старт и возврат после остановки.</summary>
    internal sealed class GaitStepScheduler
    {
        /// <summary>Левые ноги чётные, правые нечётные.</summary>
        private const int LEFT = 0;

        private const int RIGHT = 1;

        private const int LEGS_PER_PAIR = 2;

        private const int NO_LEG = -1;

        private const float BODY_CENTER = 0f;

        private const float FULL_DRIFT = 1f;

        private const float FULL_PHASE = 1f;

        private const bool FORCED = true;

        private const bool NOT_FORCED = false;

        /// <summary>Запас сравнения фазы с воротами очереди: доля периода накапливается сложением и гуляет в последнем бите.</summary>
        private const float PHASE_GATE_TOLERANCE = 0.0001f;

        private const float RETURNED_HOME_DRIFT = 0.01f;

        /// <summary>Наименьшая доля полушага для отрыва на старте: иначе нога отрывалась от миллиметра сглаживания.</summary>
        private const float STARTUP_MIN_DRIFT_SHARE = 0.1f;

        private readonly FootPlacementMemory _memory;
        private readonly FootStepPlanner _planner;
        private readonly FootPlacementConstraints _constraints;

        public GaitStepScheduler(FootPlacementMemory memory, FootStepPlanner planner, FootPlacementConstraints constraints)
        {
            _memory = memory;
            _planner = planner;
            _constraints = constraints;
        }

        /// <remarks>
        /// Очередь переходит на фазы новой походки без нового цикла. Прошлый отрыв забывается: его фаза — старой
        /// походки, мерить от неё значит мерить чужой линейкой.
        /// </remarks>
        public void SelectGait(float bodySpeed)
        {
            if (_memory.Gaits == null)
                return;

            int selected = _memory.Gaits.Select(_memory.GaitIndex, bodySpeed);

            if (selected == _memory.GaitIndex)
                return;

            _memory.GaitIndex = selected;
            _memory.NextLeg = LegAfterPhase(_memory.GaitPhase);
            _memory.LastLeg = NO_LEG;
        }

        /// <summary>Отрывает вместе с ногой все опорные ноги той же фазы — пару в быстрой походке, диагональ в рыси.</summary>
        /// <remarks>Отрываясь поодиночке, группа после смены походки на развороте не собиралась. У двуногого групп нет — фазы разные.</remarks>
        private void LiftPhaseGroup(int leg, in FootPlacementFrame frame)
        {
            for (int mate = 0; mate < _memory.LegCount; mate++)
            {
                if (mate == leg || _memory.PhaseOf(mate) != _memory.PhaseOf(leg))
                    continue;

                if (_memory.StateOf(mate).Mode != FootMode.Planted || _memory.Pairs[FootLegIndices.PairOf(mate)].IsHopping)
                    continue;

                if (_planner.TryStartStep(mate, FULL_DRIFT, FORCED, frame) == false)
                    continue;

                _memory.OutOfTurnOf(mate) = true;
                _constraints.KeepPawOrder(mate, frame.Rotation, frame.Pairs);
            }
        }

        /// <remarks>Обычная фаза на нулевой скорости медленная и надолго держала бы стопы в беговой позе.</remarks>
        public bool UpdateStoppingRecovery(
            bool justStopped,
            float previousBodySpeed,
            float bodyYaw,
            in CharacterProportions timingBody,
            float swingShare,
            CharacterAnimationSettings settings
        )
        {
            if (justStopped)
                BeginStoppingRecovery(previousBodySpeed, bodyYaw, timingBody, swingShare, settings);

            if (_memory.IsStoppingRecovery == false)
                return false;

            if (_memory.CountStepping() > 0)
                return true;

            int farthest = FarthestFromHome(out float farthestDrift);

            if (farthestDrift <= RETURNED_HOME_DRIFT)
            {
                _memory.IsStoppingRecovery = false;
                ResetStepSequence();

                return false;
            }

            FootMotion.StartReturnStep(ref _memory.StateOf(farthest), _memory.HomeOf(farthest), bodyYaw, _memory.StoppingSwingSeconds, settings);

            return true;
        }

        private void BeginStoppingRecovery(
            float previousBodySpeed,
            float bodyYaw,
            in CharacterProportions timingBody,
            float swingShare,
            CharacterAnimationSettings settings
        )
        {
            _memory.IsStoppingRecovery = true;
            _memory.StoppingSwingSeconds = FootStepper.SwingSecondsOf(previousBodySpeed, timingBody, swingShare, settings);
            ResetStepSequence();

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                bool turnsHome = _memory.StateOf(leg).Mode == FootMode.Stepping && _memory.StateOf(FootLegIndices.PartnerOf(leg)).Mode == FootMode.Planted;

                if (turnsHome)
                    FootMotion.StartReturnStep(ref _memory.StateOf(leg), _memory.HomeOf(leg), bodyYaw, _memory.StoppingSwingSeconds, settings);
            }
        }

        /// <remarks>Стопы прыгающего пояса висят в воздухе: вернуть их домой переносом — сорвать прыжок.</remarks>
        private int FarthestFromHome(out float farthestDrift)
        {
            int farthest = 0;
            farthestDrift = _memory.Pairs[FootLegIndices.PairOf(0)].IsHopping ? 0f : math.distance(_memory.StateOf(0).Position, _memory.HomeOf(0));

            for (int leg = 1; leg < _memory.LegCount; leg++)
            {
                if (_memory.Pairs[FootLegIndices.PairOf(leg)].IsHopping)
                    continue;

                float drift = math.distance(_memory.StateOf(leg).Position, _memory.HomeOf(leg));

                if (drift > farthestDrift)
                {
                    farthest = leg;
                    farthestDrift = drift;
                }
            }

            return farthest;
        }

        /// <remarks>Ноги одной фазы обязаны оторваться в одном кадре. У двуногого за отрывом всегда полупериод ожидания.</remarks>
        public void StartDueSteps(in FootPlacementFrame frame, float3 velocity, float gaitPeriod, float deltaTime)
        {
            if (_memory.HasStepSequence == false)
                BeginStartup(LeadingLegOf(velocity, frame.Rotation));

            StartStretchedStepIfAny(frame);

            for (int attempt = 0; attempt < _memory.LegCount; attempt++)
            {
                if (TryStartScheduledStep(frame, velocity, gaitPeriod, deltaTime) == false)
                    return;
            }
        }

        /// <remarks>Расстояние и угол только говорят, что назначенной ноге пора; очередь и интервал — у общей фазы.</remarks>
        private bool TryStartScheduledStep(in FootPlacementFrame frame, float3 velocity, float gaitPeriod, float deltaTime)
        {
            if (TrySkipHoppingLegs() == false)
                return false;

            // Шагнувшая вне очереди нога свою очередь пропускает: ждать, пока отстанет снова, — держать всю очередь.
            if (_memory.OutOfTurnOf(_memory.NextLeg))
            {
                _memory.OutOfTurnOf(_memory.NextLeg) = false;
                PassTurn(_memory.NextLeg);

                return true;
            }

            GiveTurnToPartnerOnDiagonal(frame, velocity);

            // Очередная нога уже упёрлась в длину — ждать фазы ей незачем. Двуногого не касается.
            bool isNextPlanted = _memory.StateOf(_memory.NextLeg).Mode != FootMode.Stepping;
            bool isUrgent = _memory.PairCount > 1 && isNextPlanted && _constraints.IsOutOfReach(_memory.NextLeg, frame.Pairs[FootLegIndices.PairOf(_memory.NextLeg)].Body);

            // Упёршаяся вбок ждать фазы тоже не обязана, но потолок ног в воздухе не пробивает: на развороте
            // так упирается почти каждая лапа, и с пробоем в воздух уходили все четыре.
            bool isCramped = isNextPlanted && _constraints.IsPastSidewaysRoom(_memory.NextLeg, frame.Pairs);
            float phaseGate = math.max(GapToNextLift() - deltaTime / math.max(gaitPeriod, math.EPSILON), 0f);
            bool isGateOpenEarly = isUrgent || isCramped || _memory.IsStartingUp;
            bool isGateClosed = isGateOpenEarly == false && _memory.StepPhaseProgress + PHASE_GATE_TOLERANCE < phaseGate;

            if (isGateClosed)
                return false;

            // Упёршаяся нога пробивает потолок ног в воздухе: опорная лапа не должна скользить.
            bool isAirFull = _memory.CountStepping() >= _memory.MaxLegsInAir() && isUrgent == false;

            if (isAirFull)
                return false;

            int leg = _memory.NextLeg;

            if (_planner.TryStartStep(leg, StartupDriftShareOf(leg), NOT_FORCED, frame) == false)
                return false;

            if (_memory.IsStartingUp && ++_memory.StartupLifts >= _memory.LegCount)
                _memory.IsStartingUp = false;

            _constraints.KeepPawOrder(leg, frame.Rotation, frame.Pairs);
            LiftPhaseGroup(leg, frame);

            _memory.GaitPhase = _memory.PhaseOf(leg);
            _memory.StepPhaseProgress = 0f;
            PassTurn(leg);

            return true;
        }

        private void GiveTurnToPartnerOnDiagonal(in FootPlacementFrame frame, float3 velocity)
        {
            int partner = FootLegIndices.PartnerOf(_memory.NextLeg);
            CharacterProportions nextBody = frame.Pairs[FootLegIndices.PairOf(_memory.NextLeg)].Body;
            bool nextMustRecoverReach = _memory.StateOf(_memory.NextLeg).Mode != FootMode.Stepping && _constraints.IsOutOfReach(_memory.NextLeg, nextBody);
            bool partnerMustRecoverReach = _memory.StateOf(partner).Mode != FootMode.Stepping && _constraints.IsOutOfReach(partner, nextBody);
            bool shouldSwap = FootStepper.IsDiagonalMovement(velocity, frame.Rotation)
                && nextMustRecoverReach == false
                && partnerMustRecoverReach;

            if (shouldSwap)
                _memory.NextLeg = partner;
        }

        private void PassTurn(int leg)
        {
            _memory.LastLeg = leg;
            _memory.LastLiftPhase = _memory.PhaseOf(leg);
            _memory.NextLeg = NextInCycle(leg);
        }

        /// <remarks>
        /// Нога четвероногого, ждущая фазы, упирается в длину раньше своей очереди. Очередь не сдвигается —
        /// её место потом пропускается.
        /// </remarks>
        private void StartStretchedStepIfAny(in FootPlacementFrame frame)
        {
            bool isAirFull = _memory.CountStepping() >= _memory.MaxLegsInAir() && _memory.IsPastTheAirLimitAllowed() == false;

            if (isAirFull)
                return;

            int leg = _memory.PairCount == 1 ? NO_LEG : StretchedLegOf(frame.Pairs);

            // Упёрлась сама очередная — её отпустит очередь; шагни другая, заняла бы потолок.
            if (leg == NO_LEG || leg == _memory.NextLeg)
                return;

            if (_planner.TryStartStep(leg, FULL_DRIFT, NOT_FORCED, frame) == false)
                return;

            _memory.OutOfTurnOf(leg) = true;
            _constraints.KeepPawOrder(leg, frame.Rotation, frame.Pairs);
        }

        private int StretchedLegOf(LegPairLayout[] pairs)
        {
            int stretched = NO_LEG;

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                if (_memory.StateOf(leg).Mode != FootMode.Planted || _memory.Pairs[FootLegIndices.PairOf(leg)].IsHopping)
                    continue;

                if (_constraints.IsOutOfRoom(leg, pairs) == false)
                    continue;

                if (stretched == NO_LEG || IsEarlierInCycle(leg, stretched))
                    stretched = leg;
            }

            return stretched;
        }

        /// <summary>Ложь — прыгают все, шагать некому.</summary>
        private bool TrySkipHoppingLegs()
        {
            for (int attempt = 0; attempt < _memory.LegCount; attempt++)
            {
                if (_memory.Pairs[FootLegIndices.PairOf(_memory.NextLeg)].IsHopping == false)
                    return true;

                _memory.NextLeg = NextInCycle(_memory.NextLeg);
            }

            return false;
        }

        /// <remarks>Та же нога второй раз подряд (очередь отдана соседке) ждёт наименьший интервал, а не цикл.</remarks>
        private float GapToNextLift()
        {
            if (_memory.LastLeg == NO_LEG)
                return 0f;

            if (_memory.NextLeg == _memory.LastLeg)
                return SmallestGap();

            return Fraction(_memory.PhaseOf(_memory.NextLeg) - _memory.LastLiftPhase);
        }

        private float SmallestGap()
        {
            float smallest = FULL_PHASE;

            for (int first = 0; first < _memory.LegCount; first++)
            {
                for (int second = 0; second < _memory.LegCount; second++)
                {
                    float gap = Fraction(_memory.PhaseOf(second) - _memory.PhaseOf(first));

                    if (gap > 0f && gap < smallest)
                        smallest = gap;
                }
            }

            return smallest;
        }

        private static float Fraction(float value)
        {
            return value - math.floor(value);
        }

        private int NextInCycle(int leg)
        {
            float phase = _memory.PhaseOf(leg);
            int next = NO_LEG;

            for (int candidate = 0; candidate < _memory.LegCount; candidate++)
            {
                bool isAfter = _memory.PhaseOf(candidate) > phase || (_memory.PhaseOf(candidate) == phase && candidate > leg);

                if (isAfter && (next == NO_LEG || IsEarlierInCycle(candidate, next)))
                    next = candidate;
            }

            return next == NO_LEG ? FirstInCycle() : next;
        }

        private int LegAfterPhase(float phase)
        {
            int next = NO_LEG;

            for (int candidate = 0; candidate < _memory.LegCount; candidate++)
            {
                bool isAfter = _memory.PhaseOf(candidate) > phase;

                if (isAfter && (next == NO_LEG || IsEarlierInCycle(candidate, next)))
                    next = candidate;
            }

            return next == NO_LEG ? FirstInCycle() : next;
        }

        private int FirstInCycle()
        {
            int first = 0;

            for (int candidate = 1; candidate < _memory.LegCount; candidate++)
            {
                if (IsEarlierInCycle(candidate, first))
                    first = candidate;
            }

            return first;
        }

        private bool IsEarlierInCycle(int leg, int other)
        {
            return _memory.PhaseOf(leg) < _memory.PhaseOf(other) || (_memory.PhaseOf(leg) == _memory.PhaseOf(other) && leg < other);
        }

        public void AdvanceGaitPhase(float gaitPeriod, float deltaTime)
        {
            float phaseDelta = deltaTime / math.max(gaitPeriod, math.EPSILON);

            _memory.GaitPhase += phaseDelta;
            _memory.StepPhaseProgress = math.min(_memory.StepPhaseProgress + phaseDelta, FULL_PHASE);

            if (_memory.GaitPhase >= FULL_PHASE)
                _memory.GaitPhase -= math.floor(_memory.GaitPhase);
        }

        /// <summary>Начинает цикл с места: первый круг ноги отрываются раньше своей фазы и шагают короче.</summary>
        /// <remarks>
        /// Из покоя отстают все стопы разом, и нога, ждущая своей фазы, тянулась по земле. Двуногого не касается.
        /// </remarks>
        private void BeginStartup(int leadingLeg)
        {
            BeginStepSequence(leadingLeg);

            _memory.IsStartingUp = _memory.PairCount > 1;
            _memory.StartupLifts = 0;
            _memory.StartupPhase = _memory.PhaseOf(leadingLeg);
        }

        private float StartupDriftShareOf(int leg)
        {
            if (_memory.IsStartingUp == false)
                return FULL_DRIFT;

            return math.max(Fraction(_memory.PhaseOf(leg) - _memory.StartupPhase), STARTUP_MIN_DRIFT_SHARE);
        }

        public void BeginStepSequence(int leadingLeg)
        {
            _memory.NextLeg = leadingLeg;
            _memory.LastLeg = NO_LEG;
            _memory.StepPhaseProgress = FULL_PHASE;
            _memory.HasStepSequence = true;
        }

        public int LeadingLegOf(float3 velocity, quaternion rotation)
        {
            float3 local = math.mul(math.inverse(rotation), new float3(velocity.x, 0f, velocity.z));
            int side = LEFT;

            if (math.abs(local.x) > math.abs(local.z))
                side = local.x >= BODY_CENTER ? RIGHT : LEFT;

            int leading = side;

            for (int leg = side + LEGS_PER_PAIR; leg < _memory.LegCount; leg += LEGS_PER_PAIR)
            {
                if (IsEarlierInCycle(leg, leading))
                    leading = leg;
            }

            return leading;
        }

        public void ResetStepSequence()
        {
            _memory.GaitPhase = 0f;
            _memory.StepPhaseProgress = FULL_PHASE;
            _memory.NextLeg = FirstInCycle();
            _memory.LastLeg = NO_LEG;
            _memory.HasStepSequence = false;
            _memory.IsStartingUp = false;

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _memory.OutOfTurnOf(leg) = false;
        }
    }
}
