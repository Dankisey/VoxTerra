using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Подъём на ступень без прыжка — общий для мобов и игрока.</summary>
    /// <remarks>
    /// Подъём начинается заранее: когда до стены столько, сколько тело пройдёт, пока поднимается, — и к стене
    /// оно приходит уже наверху, не стукаясь о неё. Скорость ограничена скоростью ступени, последний тик доводит
    /// ступни ровно до верха. Начать можно только с земли; начатый подъём идёт в своём направлении до конца,
    /// даже если ввод отпустили: иначе тело падало бы обратно. Прыжок у стены остаётся прыжком — он снимает
    /// тело с земли раньше.
    ///
    /// Всплывшему пловцу опора — поверхность воды: он начинает подъём с неё на берег не выше ступени над водой.
    /// Начатый подъём меряется так же, от поверхности, — иначе тело, по пояс вышедшее из воды, теряло бы уступ.
    /// </remarks>
    public static class StepUpRules
    {
        /// <summary>Насколько вперёд щупается стена у тела, стоящего к ней вплотную.</summary>
        private const float TOUCH_DISTANCE = 0.05f;

        /// <summary>Шаг поиска стены впереди, в метрах: мельче, чем тело проходит за тик, и меньше блока.</summary>
        private const float WALL_SEARCH_STEP = 0.1f;

        /// <param name="horizontalSpeed">Скорость тела вдоль земли в этом тике: от неё зависит, как рано начинать.</param>
        /// <param name="wantedDirection">Куда тело хочет идти; начатому подъёму не важно.</param>
        /// <param name="isAfloat">Пловец всплыл к поверхности и не прыгает: подъём можно начать с воды.</param>
        /// <param name="currentStep">Направление начатого подъёма; ноль — подъёма нет.</param>
        /// <param name="stepDirection">Направление подъёма после этого тика; ноль — подъёма нет.</param>
        /// <param name="riseSpeed">Вертикальная скорость на этот тик.</param>
        /// <returns><c>false</c> — подъёма нет: ступени впереди нет, она выше предела, мешает потолок или тело в воздухе.</returns>
        public static bool TryRise(
            IWorld world,
            MovementBody body,
            float3 feet,
            float horizontalSpeed,
            float3 wantedDirection,
            bool isGrounded,
            bool isAfloat,
            float3 currentStep,
            out float3 stepDirection,
            out float riseSpeed
        )
        {
            stepDirection = float3.zero;
            riseSpeed = 0f;

            if (body.StepHeight <= 0f)
                return false;

            bool isSteppingUp = math.lengthsq(currentStep) > 0f;
            float waterDepth = WaterDepth.Of(world, feet);

            if (isSteppingUp)
            {
                MovementBody fromSurface = WithStepAbove(body, waterDepth);

                return TryContinue(world, fromSurface, feet, horizontalSpeed, isGrounded, currentStep, out stepDirection, out riseSpeed);
            }

            float3 flatWanted = new float3(wantedDirection.x, 0f, wantedDirection.z);
            bool canStart = (isGrounded || isAfloat) && MovementStep.HasMoveDirection(flatWanted);

            if (canStart == false)
                return false;

            float3 towardStep = flatWanted / math.length(flatWanted);

            // Идущий по дну меряет ступень от ступней: иначе в ручье по колено он всходил бы на два блока.
            MovementBody starting = isAfloat ? WithStepAbove(body, waterDepth) : body;

            return TryStart(world, starting, feet, horizontalSpeed, towardStep, out stepDirection, out riseSpeed);
        }

        /// <summary>Скорость после конца подъёма: его остаток иначе подбросил бы тело над уступом.</summary>
        public static float3 WithoutLeftoverRise(float3 velocity)
        {
            return new float3(velocity.x, 0f, velocity.z);
        }

        private static bool TryStart(
            IWorld world,
            MovementBody body,
            float3 feet,
            float horizontalSpeed,
            float3 towardStep,
            out float3 stepDirection,
            out float riseSpeed
        )
        {
            stepDirection = float3.zero;
            riseSpeed = 0f;
            float farthestStart = StartDistanceOf(body, horizontalSpeed, body.StepHeight);

            if (TryFindLedge(world, body, feet, towardStep, farthestStart, out float wallDistance, out float ledgeTop) == false)
                return false;

            bool isTimeToRise = wallDistance <= StartDistanceOf(body, horizontalSpeed, ledgeTop - feet.y);

            if (isTimeToRise == false)
                return false;

            stepDirection = towardStep;
            riseSpeed = RiseSpeedTo(ledgeTop, feet, body);

            return true;
        }

        /// <remarks>
        /// Вставшее на опору тело подъём кончает: иначе на лестнице ввод не слушался бы до самого верха.
        /// Наверху, но ещё над краем, тело держит высоту, если следующим тиком встанет на уступ: оно приходит
        /// туда чуть раньше стены, и без этого соскальзывало бы обратно. Иначе подъём кончается.
        /// </remarks>
        private static bool TryContinue(
            IWorld world,
            MovementBody body,
            float3 feet,
            float horizontalSpeed,
            bool isGrounded,
            float3 currentStep,
            out float3 stepDirection,
            out float riseSpeed
        )
        {
            stepDirection = float3.zero;
            riseSpeed = 0f;

            if (isGrounded)
                return false;

            stepDirection = currentStep;
            float farthestWall = StartDistanceOf(body, horizontalSpeed, body.StepHeight);

            if (TryFindLedge(world, body, feet, currentStep, farthestWall, out _, out float ledgeTop))
            {
                riseSpeed = RiseSpeedTo(ledgeTop, feet, body);

                return true;
            }

            float3 nextFeet = feet + currentStep * (horizontalSpeed * SimulationTime.TICK_DELTA);
            // Блок под ступнями может одновременно занимать тело у угла стены: такая опора не даёт посадки.
            bool isFreeAhead = VoxelBox.IsBlocked(world, nextFeet, body.Radius, body.Height, out _, out _) == false;
            bool isAboutToStand = isFreeAhead && VoxelBox.IsSupported(world, nextFeet, body.Radius);

            if (isAboutToStand)
                return true;

            stepDirection = float3.zero;

            return false;
        }

        /// <summary>С какого расстояния до стены начинать: столько тело пройдёт, пока поднимается, и ещё тик про запас.</summary>
        private static float StartDistanceOf(MovementBody body, float horizontalSpeed, float rise)
        {
            float riseSeconds = rise / body.StepSpeed + SimulationTime.TICK_DELTA;

            return TOUCH_DISTANCE + horizontalSpeed * riseSeconds;
        }

        /// <summary>Ищет ближайшую стену впереди не дальше заданного и уступ на ней.</summary>
        /// <remarks>Проверяются те же коробки, что у движения (<see cref="VoxelBox"/>), с шагом мельче блока.</remarks>
        private static bool TryFindLedge(
            IWorld world,
            MovementBody body,
            float3 feet,
            float3 direction,
            float farthest,
            out float wallDistance,
            out float ledgeTop
        )
        {
            wallDistance = 0f;
            ledgeTop = feet.y;
            int probes = (int)math.ceil(math.max(farthest - TOUCH_DISTANCE, 0f) / WALL_SEARCH_STEP);

            for (int probe = 0; probe <= probes; probe++)
            {
                float distance = math.min(TOUCH_DISTANCE + probe * WALL_SEARCH_STEP, farthest);
                float3 ahead = feet + direction * distance;
                bool isWallAhead = VoxelBox.IsBlocked(world, ahead, body.Radius, body.Height, out _, out _);

                if (isWallAhead == false)
                    continue;

                wallDistance = distance;

                return LedgeFinder.TryFindAhead(world, feet, direction, distance, body.Radius, body.Height, body.StepHeight, out ledgeTop);
            }

            return false;
        }

        /// <remarks>Ступни могут быть на ошибку float выше верха: опускать их подъём не должен.</remarks>
        private static float RiseSpeedTo(float ledgeTop, float3 feet, MovementBody body)
        {
            float speedToTop = (ledgeTop - feet.y) / SimulationTime.TICK_DELTA;

            return math.clamp(speedToTop, 0f, body.StepSpeed);
        }

        /// <summary>Ступень, отмеренная от поверхности воды над ступнями, а не от самих ступней.</summary>
        private static MovementBody WithStepAbove(MovementBody body, float waterDepth)
        {
            body.StepHeight += waterDepth;

            return body;
        }
    }
}
