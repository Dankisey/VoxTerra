using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    /// <summary>Цель обычного шага с упреждением движения и поворота.</summary>
    internal sealed class FootStepPlanner
    {
        private const float FULL_PHASE = 1f;

        private const float EVEN_SHARE = 0.5f;

        private const bool IS_GROUNDED_TARGET = true;

        /// <summary>За период ноги встают две стопы: наименьший интервал одной ноги — два шага общей частоты.</summary>
        private const float STEPS_PER_PERIOD = 2f;

        private readonly FootPlacementMemory _memory;
        private readonly FootPlacementConstraints _constraints;

        public FootStepPlanner(FootPlacementMemory memory, FootPlacementConstraints constraints)
        {
            _memory = memory;
            _constraints = constraints;
        }

        public void RefreshStepTargets(in FootPlacementFrame frame, float deltaTime)
        {
            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                int pair = FootLegIndices.PairOf(leg);

                UpdateStepTargetConstraints(leg, frame, deltaTime);

                bool isSwinging = _memory.StateOf(leg).Mode == FootMode.Stepping && _memory.StateOf(leg).IsLanding == false;

                if (isSwinging)
                    _constraints.KeepPawOrder(leg, frame.Rotation, frame.Pairs);
            }
        }

        /// <remarks>
        /// За перенос корпус уедет и довернёт: обрезка цели от текущего таза съела бы упреждение уже на следующем
        /// кадре. Боковому и быстрому диагональному шагу граница по соседке не нужна — у них своя раскладка.
        /// </remarks>
        private void UpdateStepTargetConstraints(int leg, in FootPlacementFrame frame, float deltaTime)
        {
            ref FootState foot = ref _memory.StateOf(leg);

            // Переносу на уступ цель задана верхом уступа: от будущего таза её срезало бы обратно к кромке.
            if (foot.Mode != FootMode.Stepping || foot.IsLanding || foot.IsOverLedge)
                return;

            int pair = FootLegIndices.PairOf(leg);
            CharacterProportions body = frame.Pairs[pair].Body;
            float swingShare = frame.SwingShare;
            CharacterAnimationSettings settings = frame.Settings;
            float remainingSwing = math.max(foot.SwingSeconds * (FULL_PHASE - foot.SwingProgress) - deltaTime, 0f);
            bool isCarriedByTurn = IsCarriedByTurn(frame.Pairs[pair]);
            quaternion turn = TurnOver(remainingSwing, frame);
            quaternion rotation = isCarriedByTurn ? math.mul(turn, frame.Rotation) : frame.Rotation;
            float3 velocity = isCarriedByTurn ? ChordVelocityOver(remainingSwing, frame) : _memory.Pairs[pair].Velocity;
            float3 pairRoot = isCarriedByTurn ? TurnedAroundRoot(_memory.Pairs[pair].Root, turn) : _memory.Pairs[pair].Root;
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float3 futureRoot = pairRoot + horizontal * remainingSwing;
            float3 futureHip = futureRoot + new float3(0f, body.HipHeight, 0f);
            StepLayout layout = StepLayout.Of(velocity, rotation, body, swingShare, settings);

            if (isCarriedByTurn)
                layout = layout.WithoutDiagonalSplit();

            if (layout.KeepsBesidePartner)
            {
                float3 partnerPlace = isCarriedByTurn
                    ? TurnedAroundRoot(_memory.HomeOf(FootLegIndices.PartnerOf(leg)), turn)
                    : _memory.StateOf(FootLegIndices.PartnerOf(leg)).Position;

                foot.SwingTo = FootStepper.ClampedBesideOther(
                    foot.SwingTo,
                    partnerPlace,
                    futureRoot,
                    rotation,
                    FootLegIndices.SideSignOf(leg),
                    body
                );
            }

            foot.SwingTo = FootStepper.ConstrainedToJoint(
                foot.SwingTo,
                futureHip,
                rotation,
                body.LegReach,
                body.FootClearance,
                body.StanceHalfWidth
            );
        }

        /// <remarks>Обе ноги пары в воздухе разом — фаза полёта, только когда шаг упёрся в анатомический предел.</remarks>
        public bool TryStartStep(int leg, float driftShare, bool isForced, in FootPlacementFrame frame)
        {
            ref FootState foot = ref _memory.StateOf(leg);

            if (foot.Mode == FootMode.Stepping)
                return false;

            int pair = FootLegIndices.PairOf(leg);
            FootState partner = _memory.StateOf(FootLegIndices.PartnerOf(leg));
            bool isInStepWithPartner = IsInStepWithPartner(leg);
            float3 home = _memory.HomeOf(leg);
            float3 root = _memory.Pairs[pair].Root;
            float3 velocity = _memory.Pairs[pair].Velocity;
            CharacterProportions body = frame.Pairs[pair].Body;
            CharacterAnimationSettings settings = frame.Settings;
            bool isOutOfReach = FootMotion.IsOutOfReach(foot, _memory.Pairs[pair].Hip, frame.Rotation, body) || _constraints.IsPastSidewaysRoom(leg, frame.Pairs);
            float shortestStepInterval = STEPS_PER_PERIOD / math.max(settings.Legs.MaxStepsPerSecond, math.EPSILON);
            bool isTooSoon = isForced == false && isOutOfReach == false && foot.SecondsSinceStep < shortestStepInterval;

            if (isTooSoon)
                return false;

            float drift = math.distance(foot.Position, home);
            float yawDrift = math.abs(FootStepper.WrappedAngle(frame.BodyYaw - foot.Yaw));
            float reach = FootStepper.StepReachOf(home, velocity, root, frame.Rotation, body);
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            float halfStep = FootStepper.HalfStepLengthOf(speed, reach, body, frame.SwingShare, settings);
            bool hasDrifted = drift > halfStep * driftShare;
            bool hasTurned = yawDrift > math.radians(settings.Legs.MaxFootYawDrift);

            if (isForced == false && hasDrifted == false && hasTurned == false)
                return false;

            bool isOutrunningTheLegs = halfStep >= FootStepper.UsableStepReachOf(reach, settings) - math.EPSILON;
            bool isFarBehind = isOutrunningTheLegs && drift > halfStep * settings.Legs.FlightThresholdShare;
            bool waitsForPartner = isForced == false
                && partner.Mode == FootMode.Stepping
                && isInStepWithPartner == false
                && isFarBehind == false
                && isOutOfReach == false;

            if (waitsForPartner)
                return false;

            float3 target = IsCarriedByTurn(frame.Pairs[pair])
                ? TurningStepTargetOf(leg, home, body, frame)
                : FootStepper.StepTargetOf(
                    frame.World,
                    home,
                    velocity,
                    root,
                    frame.Rotation,
                    partner.Position,
                    FootLegIndices.SideSignOf(leg),
                    IS_GROUNDED_TARGET,
                    body,
                    frame.SwingSeconds,
                    halfStep,
                    StepLayout.Of(velocity, frame.Rotation, body, frame.SwingShare, settings),
                    settings
                );
            float targetYaw = FootMotion.PlantYawOf(frame.BodyYaw, frame.TurnRate, settings);

            // Цель на уступе выше обычного подъёма стопы: по прямой стопа прошла бы сквозь угол блока.
            bool isOntoLedge = target.y - foot.Rendered.y > settings.Legs.MaxFootRise;

            if (isOntoLedge)
                FootMotion.StartLedgeStep(ref foot, target, targetYaw, frame.SwingSeconds, settings);
            else
                FootMotion.StartStep(ref foot, target, targetYaw, frame.SwingSeconds, settings);

            return true;
        }

        /// <remarks>Пояс над корнем разворот только крутит на месте — так шагает двуногий, и его путь не меняется.</remarks>
        public static bool IsCarriedByTurn(in LegPairLayout layout)
        {
            return layout.ForwardOffset != 0f;
        }

        /// <remarks>
        /// На развороте скорость вынесенного пояса почти вся от поворота, поэтому раскладку решает скорость тела,
        /// а поворот переносит дом и пояс вокруг корня. Граница по соседке — её дом в той же позе: стоящую соседку
        /// поворот уводит под брюхо.
        /// </remarks>
        private float3 TurningStepTargetOf(int leg, float3 home, in CharacterProportions body, in FootPlacementFrame frame)
        {
            float midStanceSeconds = frame.SwingSeconds + (frame.GaitPeriod - frame.SwingSeconds) * EVEN_SHARE;
            quaternion turn = TurnOver(midStanceSeconds, frame);
            float3 turnedHome = TurnedAroundRoot(home, turn);
            float3 turnedPartnerHome = TurnedAroundRoot(_memory.HomeOf(FootLegIndices.PartnerOf(leg)), turn);
            float3 turnedPairRoot = TurnedAroundRoot(_memory.Pairs[FootLegIndices.PairOf(leg)].Root, turn);
            quaternion turnedRotation = math.mul(turn, frame.Rotation);
            float3 chordVelocity = ChordVelocityOver(midStanceSeconds, frame);
            float reach = FootStepper.StepReachOf(turnedHome, chordVelocity, turnedPairRoot, turnedRotation, body);
            float halfStep = BodyHalfStepOf(reach, body, frame);
            StepLayout layout = StepLayout.Of(chordVelocity, turnedRotation, body, frame.SwingShare, frame.Settings).WithoutDiagonalSplit();

            return FootStepper.StepTargetOf(
                frame.World,
                turnedHome,
                chordVelocity,
                turnedPairRoot,
                turnedRotation,
                turnedPartnerHome,
                FootLegIndices.SideSignOf(leg),
                IS_GROUNDED_TARGET,
                body,
                frame.SwingSeconds,
                halfStep,
                layout,
                frame.Settings
            );
        }

        /// <remarks>
        /// Не от линейного периода по скорости тела: на развороте темп задаёт угловой, более короткий, и полушаг
        /// медленной ходьбы уносил цель вперёд. На прямой оба периода совпадают.
        /// </remarks>
        private float BodyHalfStepOf(float reach, in CharacterProportions body, in FootPlacementFrame frame)
        {
            float speed = math.length(new float3(_memory.BodyVelocity.x, 0f, _memory.BodyVelocity.z));
            float usable = FootStepper.UsableStepReachOf(reach, frame.Settings);
            float stanceSeconds = math.max(frame.GaitPeriod - frame.SwingSeconds, 0f);
            float shortest = math.min(frame.Settings.Legs.MinHalfStepLength, usable);

            return math.clamp(stanceSeconds * speed * EVEN_SHARE, shortest, usable);
        }

        /// <summary>Скорость тела, довёрнутая на половину поворота: вдоль хорды дуги, а не касательной, которая уводит цель наружу поворота.</summary>
        private float3 ChordVelocityOver(float seconds, in FootPlacementFrame frame)
        {
            quaternion halfTurn = TurnOver(seconds * EVEN_SHARE, frame);

            return math.mul(halfTurn, _memory.BodyVelocity);
        }

        /// <remarks>
        /// Только разворот, который держится: однокадровая поправка курса, продлённая до середины опоры, ставила
        /// лапы враскоряку. См. <see cref="SteadyTurnTracker"/>.
        /// </remarks>
        private static quaternion TurnOver(float seconds, in FootPlacementFrame frame)
        {
            return quaternion.RotateY(frame.SteadyTurnRate * seconds);
        }

        private float3 TurnedAroundRoot(float3 point, quaternion turn)
        {
            return _memory.PreviousRoot + math.mul(turn, point - _memory.PreviousRoot);
        }

        /// <remarks>Запрет «обе ноги пары в воздухе» — двуногий; у зверя в быстрой походке пара отталкивается вместе.</remarks>
        private bool IsInStepWithPartner(int leg)
        {
            return _memory.PhaseOf(leg) == _memory.PhaseOf(FootLegIndices.PartnerOf(leg));
        }
    }
}
